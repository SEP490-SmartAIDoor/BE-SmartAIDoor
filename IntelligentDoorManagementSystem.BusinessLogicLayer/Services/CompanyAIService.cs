using AutoMapper;
using Azure.Storage.Blobs;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Responses.CompanyModelResponse;
using BusinessLogicLayer.Models.Training;
using BusinessLogicLayer.Publisher;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using Hangfire;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    public class CompanyAIService : ICompanyAIService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CompanyAIService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly string _modelStoragePath;
        private readonly string _azureBlobConnectionString;
        private readonly string _azureBlobModelContainer;
        private readonly RabbitMQPublisher _rabbitPublisher;
        private readonly IMessageQueueService _messageQueueService;
        private readonly INotificationService _notificationService;

        public CompanyAIService(
            IUnitOfWork unitOfWork,
            ILogger<CompanyAIService> logger,
            IHttpContextAccessor httpContextAccessor,
            IMapper mapper,
            IConfiguration configuration,
            RabbitMQPublisher rabbitPublisher,
            INotificationService notificationService,
            IMessageQueueService messageQueueService)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _mapper = mapper;
            _configuration = configuration;
            _azureBlobConnectionString = _configuration["AzureStorage:ConnectionString"];
            _azureBlobModelContainer = _configuration["AzureStorage:ModelContainer"];
            // Đường dẫn đến thư mục lưu trữ model (lấy từ cấu hình hoặc mặc định)
            _modelStoragePath = _configuration["ModelStorage:Path"] ?? Path.Combine(Directory.GetCurrentDirectory(), "Models");

            // Đảm bảo thư mục tồn tại
            if (!Directory.Exists(_modelStoragePath))
            {
                Directory.CreateDirectory(_modelStoragePath);
            }
            _rabbitPublisher = rabbitPublisher;
            _notificationService = notificationService;
            _messageQueueService = messageQueueService;
        }

        public async Task<(bool Success, string Message, Guid? CompanyModelId)> StartTrainingAsync(Guid companyId, string modelVersion = "1.0", bool skipUserValidation = false)
        {
            try
            {
                // Chỉ xác thực công ty nếu không bỏ qua xác thực người dùng
                if (!skipUserValidation)
                {
                    // Validate company access (xác thực user có quyền truy cập công ty)
                    await ValidateCompanyAccessAsync(companyId);
                }

                // Check if there are faces waiting for training
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var hasFacesToTrain = await employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .AnyAsync(ef => ef.Employee.CompanyID == companyId &&
                                 (ef.Status == FaceStatus.Active || ef.Status == FaceStatus.PendingTraining) &&
                                 !ef.IsTrainedInModel && !ef.IsDeleted);

                if (!hasFacesToTrain)
                {
                    return (false, "Không có bức ảnh nào cần được train, vui lòng duyệt bức ảnh nhân viên nếu có", null);
                }

                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var existingTrainingModels = await companyModelRepository.GetQueryable()
                    .Where(m => m.CompanyID == companyId &&
                                m.Status == ModelStatus.Training &&
                                !m.IsDeleted)
                    .ToListAsync();

                foreach (var model in existingTrainingModels)
                {
                    model.Status = ModelStatus.Failed;
                    model.TrainingMetrics = "Automatically marked as Failed due to retry.";
                    companyModelRepository.Update(model);
                }

                _logger.LogInformation($"Marked {existingTrainingModels.Count} stale training models as Failed before starting new training for company {companyId}");

                // Mark faces as pending training
                var facesToTrain = await employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .Where(ef => ef.Employee.CompanyID == companyId &&
                               (ef.Status == FaceStatus.Active || ef.Status == FaceStatus.PendingTraining) &&
                               !ef.IsTrainedInModel && !ef.IsDeleted)
                    .ToListAsync();

                foreach (var face in facesToTrain)
                {
                    face.Status = FaceStatus.PendingTraining;
                    employeeFaceRepository.Update(face);
                }

                // Create a pending company model record
                var companyModel = new CompanyModel
                {
                    Id = Guid.NewGuid(),
                    CompanyID = companyId,
                    ModelName = $"FaceRecognition_{DateTime.Now:yyyyMMdd}",
                    Version = modelVersion,
                    ModelPath = string.Empty,
                    Status = ModelStatus.Training,
                    TrainedDate = DateTime.Now,
                    TrainingMetrics = string.Empty,
                    TotalFacesCount = 0,
                    TotalEmployeesCount = 0,
                    CreatedDate = DateTime.Now,
                    IsDeleted = false
                };

                await companyModelRepository.AddAsync(companyModel);
                await _unitOfWork.SaveChangesAsync();

                // Check AI Service availability first
                bool isAIServiceAvailable = await _messageQueueService.IsAIServiceAvailableAsync();
                if (!isAIServiceAvailable)
                {
                    _logger.LogError($"AI Training Service is not available for company {companyId}");

                    // Update model status
                    companyModel.Status = ModelStatus.Failed;
                    companyModel.TrainingMetrics = "AI Training Service is currently unavailable";
                    companyModelRepository.Update(companyModel);

                    // Restore face statuses
                    foreach (var face in facesToTrain)
                    {
                        face.Status = FaceStatus.Active;
                        employeeFaceRepository.Update(face);
                    }

                    await _unitOfWork.SaveChangesAsync();

                    return (false, "Hệ thống AI Training đang không khả dụng. Vui lòng thử lại sau hoặc liên hệ bộ phận hỗ trợ.", companyModel.Id);
                }

                // Gửi yêu cầu tới RabbitMQ và kiểm tra kết quả
                bool publishSuccess = _rabbitPublisher.PublishTrainingRequest(companyId, modelVersion, companyModel.Id);

                if (!publishSuccess)
                {
                    _logger.LogError($"Failed to connect to RabbitMQ for company {companyId}");

                    // Cập nhật trạng thái model
                    companyModel.Status = ModelStatus.Failed;
                    companyModel.TrainingMetrics = "Failed to connect to AI training system";
                    companyModelRepository.Update(companyModel);

                    // Khôi phục trạng thái của các khuôn mặt
                    foreach (var face in facesToTrain)
                    {
                        face.Status = FaceStatus.Active;
                        employeeFaceRepository.Update(face);
                    }

                    await _unitOfWork.SaveChangesAsync();

                    return (false, "Không thể kết nối đến hệ thống AI Training. Vui lòng thử lại sau hoặc liên hệ bộ phận hỗ trợ.", companyModel.Id);
                }

                return (true, "AI Training process initiated successfully", companyModel.Id);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, $"Unauthorized access attempt for company {companyId}");
                return (false, ex.Message, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error starting training for company {companyId}");
                return (false, $"An error occurred: {ex.Message}", null);
            }
        }

        public async Task<bool> UpdateTrainingProgressAsync(Guid companyId, int progress)
        {
            try
            {
                // Find the latest model in training status
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId &&
                              cm.Status == ModelStatus.Training &&
                              !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (model == null)
                {
                    _logger.LogWarning($"No active training model found for company {companyId}");
                    return false;
                }

                // Cập nhật thông tin tiến trình trong TrainingMetrics
                Dictionary<string, object> metricsData;

                if (!string.IsNullOrEmpty(model.TrainingMetrics))
                {
                    try
                    {
                        metricsData = JsonSerializer.Deserialize<Dictionary<string, object>>(model.TrainingMetrics) ?? new Dictionary<string, object>();
                    }
                    catch
                    {
                        metricsData = new Dictionary<string, object>();
                    }
                }
                else
                {
                    metricsData = new Dictionary<string, object>();
                }

                // Cập nhật tiến trình và thời gian cập nhật
                metricsData["progress"] = progress;
                metricsData["last_updated"] = DateTime.Now.ToString("o");

                // Lưu lại vào model
                model.TrainingMetrics = JsonSerializer.Serialize(metricsData);
                companyModelRepository.Update(model);

                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation($"Training progress updated for company {companyId}: {progress}%");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating training progress for company {companyId}");
                return false;
            }
        }

        public async Task<bool> CompleteTrainingAsync(Guid companyId, string trainingResult)
        {
            try
            {
                _logger.LogInformation($"Completing training for company {companyId}, result: {trainingResult}");

                // Parse training result với case insensitive để xử lý cả camelCase và PascalCase
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<TrainingResult>(trainingResult, options);

                // Xác định xem có phải là thành công một phần không dựa trên cả PartiallyFailed và FaceResults
                bool hasFailedFaces = result.PartiallyFailed;
                List<string> failedEmployeeIds = new List<string>();
                HashSet<string> uniqueFailedEmployees = new HashSet<string>();

                // Đọc danh sách failedEmployees trực tiếp từ kết quả nếu có
                if (result.FailedEmployees != null && result.FailedEmployees.Any())
                {
                    _logger.LogInformation($"Found {result.FailedEmployees.Count} failed employees in result");
                    foreach (var empId in result.FailedEmployees)
                    {
                        uniqueFailedEmployees.Add(empId);
                        failedEmployeeIds.Add(empId);
                    }
                    hasFailedFaces = true;
                }

                // Tiếp tục kiểm tra FaceResults nếu có
                if (result.FaceResults != null && result.FaceResults.Any())
                {
                    // Kiểm tra xem có khuôn mặt nào thất bại không
                    hasFailedFaces = hasFailedFaces || result.FaceResults.Any(fr => !fr.Success);

                    // Update face statuses
                    var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

                    foreach (var faceResult in result.FaceResults)
                    {
                        try
                        {
                            // Cập nhật trạng thái khuôn mặt
                            if (Guid.TryParse(faceResult.FaceId, out Guid faceId))
                            {
                                var face = await employeeFaceRepository.GetQueryable()
                                    .Include(f => f.Employee)
                                    .FirstOrDefaultAsync(f => f.Id == faceId);

                                if (face != null)
                                {
                                    face.Status = faceResult.Success ? FaceStatus.Active : FaceStatus.Failed;
                                    face.IsTrainedInModel = faceResult.Success;
                                    employeeFaceRepository.Update(face);

                                    // Thêm employeeId vào danh sách thất bại nếu không thành công
                                    if (!faceResult.Success && face.EmployeeID.HasValue)
                                    {
                                        uniqueFailedEmployees.Add(face.EmployeeID.Value.ToString());

                                        // Nếu không tìm thấy tên nhân viên, dùng ID
                                        string employeeName = face.Employee?.EmployeeName ?? face.EmployeeID.Value.ToString();
                                        if (!failedEmployeeIds.Contains(employeeName))
                                        {
                                            failedEmployeeIds.Add(employeeName);
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception faceEx)
                        {
                            _logger.LogError(faceEx, $"Error updating face {faceResult.FaceId}");
                        }
                    }
                }
                else
                {
                    // Không có FaceResults, cập nhật tất cả các khuôn mặt đang chờ đào tạo
                    var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                    var pendingFaces = await employeeFaceRepository.GetQueryable()
                        .Include(ef => ef.Employee)
                        .Where(ef => ef.Employee.CompanyID == companyId &&
                                   ef.Status == FaceStatus.PendingTraining &&
                                   !ef.IsDeleted)
                        .ToListAsync();

                    _logger.LogInformation($"Updating {pendingFaces.Count} pending faces");

                    // Nếu có danh sách failed employees, đánh dấu không thành công
                    foreach (var face in pendingFaces)
                    {
                        if (face.EmployeeID.HasValue && uniqueFailedEmployees.Contains(face.EmployeeID.Value.ToString()))
                        {
                            face.Status = FaceStatus.Failed;
                            face.IsTrainedInModel = false;
                            _logger.LogInformation($"Face {face.Id} for employee {face.EmployeeID} marked as Failed");
                        }
                        else
                        {
                            face.Status = FaceStatus.Active;
                            face.IsTrainedInModel = true;
                            _logger.LogInformation($"Face {face.Id} for employee {face.EmployeeID} marked as Active");
                        }
                        employeeFaceRepository.Update(face);
                    }
                }

                // Tìm và cập nhật company model
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId &&
                              cm.Status == ModelStatus.Training &&
                              !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                Guid? modelIdToBeDeployed = null;

                Dictionary<string, object> metricsObj = new Dictionary<string, object>();

                // Xử lý metrics từ result object
                if (result.Metrics != null)
                {
                    try
                    {
                        // Copy metrics trực tiếp nếu đã là Dictionary<string, object>
                        metricsObj = result.Metrics;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"Could not process metrics: {ex.Message}");
                        metricsObj = new Dictionary<string, object>
                {
                    { "metrics_error", "Could not process metrics" }
                };
                    }
                }

                // Thêm thông tin về thất bại một phần
                if (hasFailedFaces)
                {
                    metricsObj["partially_failed"] = true;
                    metricsObj["failed_employees"] = uniqueFailedEmployees.ToList();
                    metricsObj["failed_employees_count"] = uniqueFailedEmployees.Count;
                }

                if (model != null)
                {
                    // Đặt trạng thái model thành Active
                    model.Status = ModelStatus.Active;
                    model.ModelPath = result.ModelPath;
                    model.TrainingMetrics = JsonSerializer.Serialize(metricsObj);
                    model.TotalFacesCount = result.TotalFacesCount;
                    model.TotalEmployeesCount = result.TotalEmployeesCount;
                    companyModelRepository.Update(model);
                    modelIdToBeDeployed = model.Id;

                    _logger.LogInformation($"Updated existing model {model.Id} to Active status");
                }
                else
                {
                    // Tạo model mới nếu không tìm thấy model đang training
                    _logger.LogWarning($"No training model found for company {companyId}, creating new model");

                    var newModel = new CompanyModel
                    {
                        Id = Guid.NewGuid(),
                        CompanyID = companyId,
                        ModelName = $"FaceRecognition_{DateTime.Now:yyyyMMdd}",
                        Version = result.ModelVersion,
                        ModelPath = result.ModelPath,
                        Status = ModelStatus.Active,
                        TrainedDate = DateTime.Now,
                        TrainingMetrics = JsonSerializer.Serialize(metricsObj),
                        TotalFacesCount = result.TotalFacesCount,
                        TotalEmployeesCount = result.TotalEmployeesCount,
                        CreatedDate = DateTime.Now,
                        IsDeleted = false
                    };

                    await companyModelRepository.AddAsync(newModel);
                    modelIdToBeDeployed = newModel.Id;

                    _logger.LogInformation($"Created new model {newModel.Id} with Active status");
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation($"Training completed {(hasFailedFaces ? "with some failures" : "successfully")} for company {companyId}");

                // Gửi thông báo dựa trên kết quả
                if (hasFailedFaces && failedEmployeeIds.Count > 0)
                {
                    int successCount = result.TotalEmployeesCount - uniqueFailedEmployees.Count;

                    _logger.LogInformation($"Sending partial success notification: {successCount} succeeded, {uniqueFailedEmployees.Count} failed");

                    await _notificationService.SendTrainingPartialSuccessNotificationAsync(
                        companyId,
                        modelIdToBeDeployed.Value,
                        successCount,
                        uniqueFailedEmployees.Count,
                        failedEmployeeIds
                    );
                }
                else
                {
                    _logger.LogInformation($"Sending success notification: {result.TotalFacesCount} faces, {result.TotalEmployeesCount} employees");

                    await _notificationService.SendTrainingSuccessNotificationAsync(
                        companyId,
                        modelIdToBeDeployed.Value,
                        result.TotalFacesCount,
                        result.TotalEmployeesCount
                    );
                }

                if (modelIdToBeDeployed.HasValue)
                {
                    _rabbitPublisher.PublishTrainingCompleted(companyId, modelIdToBeDeployed.Value);

                    _logger.LogInformation($"Scheduling auto-deployment for model {modelIdToBeDeployed.Value} of company {companyId}");

                    var jobId = BackgroundJob.Schedule(
                        () => DeployModelAsync(companyId, modelIdToBeDeployed.Value, true),
                        TimeSpan.FromSeconds(5) // Reduce to 5 seconds for demonstration purposes
                    );

                    _logger.LogInformation($"Auto-deployment job scheduled with ID: {jobId}");
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error completing training for company {companyId}");
                return false;
            }
        }

        public async Task<bool> HandleTrainingErrorAsync(string companyId, string errorMessage)
        {
            try
            {
                _logger.LogInformation($"Handling training error for company {companyId}, error: {errorMessage}");

                if (!Guid.TryParse(companyId, out Guid companyGuid))
                {
                    _logger.LogError($"Invalid company ID format: {companyId}");
                    return false;
                }

                // Parse error details nếu có
                Dictionary<string, object> errorDetails = null;
                List<string> failedEmployeeIds = new List<string>();

                try
                {
                    // Kiểm tra xem errorMessage đã là JSON hay chỉ là string đơn giản
                    if (errorMessage.StartsWith("{") && errorMessage.EndsWith("}"))
                    {
                        // Nếu là JSON, deserialize để lấy thông tin chi tiết
                        var errorObj = JsonSerializer.Deserialize<JsonElement>(errorMessage);

                        // Trích xuất danh sách nhân viên thất bại
                        if (errorObj.TryGetProperty("errorDetails", out JsonElement errorDetailsElem))
                        {
                            if (errorDetailsElem.TryGetProperty("failed_employees", out JsonElement failedEmpElem) &&
                                failedEmpElem.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var elem in failedEmpElem.EnumerateArray())
                                {
                                    failedEmployeeIds.Add(elem.GetString());
                                }
                                _logger.LogInformation($"Found {failedEmployeeIds.Count} failed employees in error details");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Could not parse error message as JSON: {ex.Message}. Treating as simple string.");
                }

                // Tìm model đang trong trạng thái training
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyGuid &&
                              cm.Status == ModelStatus.Training &&
                              !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (model == null)
                {
                    _logger.LogWarning($"No active training model found for company {companyId}");
                    // Vẫn tiếp tục xử lý các khuôn mặt đang chờ
                }

                bool isPartialFailure = failedEmployeeIds.Count > 0;
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

                if (isPartialFailure)
                {
                    // Xử lý thất bại một phần - một số nhân viên không thể được xử lý
                    _logger.LogInformation($"Processing partial failure for {failedEmployeeIds.Count} employees");

                    foreach (var failedEmployeeId in failedEmployeeIds)
                    {
                        if (Guid.TryParse(failedEmployeeId, out Guid empId))
                        {
                            var facesToUpdate = await employeeFaceRepository.GetQueryable()
                                .Where(ef => ef.EmployeeID == empId &&
                                          ef.Status == FaceStatus.PendingTraining &&
                                          !ef.IsDeleted)
                                .ToListAsync();

                            _logger.LogInformation($"Found {facesToUpdate.Count} pending faces for employee {empId}");

                            foreach (var face in facesToUpdate)
                            {
                                // Nếu là lỗi phát hiện khuôn mặt, đánh dấu là Failed
                                if (errorMessage.Contains("no face detected") ||
                                    errorMessage.Contains("no valid faces") ||
                                    errorMessage.Contains("không phát hiện khuôn mặt"))
                                {
                                    face.Status = FaceStatus.Failed;
                                    _logger.LogWarning($"Face {face.Id} for employee {empId} marked as Failed due to detection failure");
                                }
                                else
                                {
                                    // Đối với các lỗi khác, đặt lại thành Active để có thể thử lại
                                    face.Status = FaceStatus.Active;
                                    _logger.LogWarning($"Face {face.Id} for employee {empId} reset to Active due to training error");
                                }
                                face.IsTrainedInModel = false;
                                employeeFaceRepository.Update(face);
                            }
                        }
                        else
                        {
                            _logger.LogWarning($"Invalid employee ID format in failed employees list: {failedEmployeeId}");
                        }
                    }
                }
                else
                {
                    // Thất bại hoàn toàn - đặt lại tất cả các khuôn mặt đang chờ
                    var pendingFaces = await employeeFaceRepository.GetQueryable()
                        .Include(ef => ef.Employee)
                        .Where(ef => ef.Employee.CompanyID == companyGuid &&
                                  ef.Status == FaceStatus.PendingTraining)
                        .ToListAsync();

                    _logger.LogInformation($"Processing complete failure, resetting {pendingFaces.Count} pending faces");

                    foreach (var face in pendingFaces)
                    {
                        // Đối với lỗi phát hiện khuôn mặt, đánh dấu là Failed
                        if (errorMessage.Contains("no face detected") ||
                            errorMessage.Contains("no valid faces") ||
                            errorMessage.Contains("không phát hiện khuôn mặt"))
                        {
                            face.Status = FaceStatus.Failed;
                            _logger.LogWarning($"Face {face.Id} marked as Failed due to detection failure");
                        }
                        else
                        {
                            // Đối với các lỗi khác, đặt lại thành Active để có thể thử lại
                            face.Status = FaceStatus.Active;
                            _logger.LogInformation($"Face {face.Id} reset to Active due to general training error");
                        }
                        face.IsTrainedInModel = false;
                        employeeFaceRepository.Update(face);
                    }
                }

                // Nếu model tồn tại, đánh dấu là failed
                if (model != null)
                {
                    model.Status = ModelStatus.Failed;

                    var metricsObj = new Dictionary<string, object>
            {
                { "error", errorMessage }
            };

                    if (isPartialFailure)
                    {
                        metricsObj["partial_failure"] = true;
                        metricsObj["failed_employees"] = failedEmployeeIds;
                        metricsObj["failed_employees_count"] = failedEmployeeIds.Count;
                    }

                    model.TrainingMetrics = JsonSerializer.Serialize(metricsObj);
                    companyModelRepository.Update(model);
                    _logger.LogInformation($"Updated model {model.Id} status to Failed");
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogWarning($"Training {(isPartialFailure ? "partially failed" : "failed")} for company {companyId}: {errorMessage}");

                // Gửi thông báo về lỗi đào tạo
                await _notificationService.SendTrainingFailedNotificationAsync(companyGuid, errorMessage);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error handling training error for company {companyId}");
                return false;
            }
        }

        public async Task<(bool Success, object Data, string Message)> GetCompanyModelsAsync(Guid companyId)
        {
            try
            {
                // Validate company access
                await ValidateCompanyAccessAsync(companyId);

                // Get all models for this company
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var models = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId && !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .ToListAsync();

                // Map to response DTO to avoid circular references
                var modelResponses = _mapper.Map<List<CompanyModelResponse>>(models);

                return (true, modelResponses, "Models retrieved successfully");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, $"Unauthorized access attempt for company {companyId}");
                return (false, null, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving models for company {companyId}");
                return (false, null, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, object Data, string Message)> GetTrainingStatusAsync(Guid companyId)
        {
            try
            {
                // Validate company access
                await ValidateCompanyAccessAsync(companyId);

                // Get latest model for this company
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var latestModel = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId && !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (latestModel == null)
                {
                    return (true, new TrainingStatusResponse { HasActiveTraining = false }, "No training history found");
                }

                // If the latest model is in training status
                var isTraining = latestModel.Status == ModelStatus.Training;

                var response = new TrainingStatusResponse
                {
                    HasActiveTraining = isTraining,
                    LatestModel = _mapper.Map<TrainingModelInfo>(latestModel)
                };

                return (true, response, "Training status retrieved successfully");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, $"Unauthorized access attempt for company {companyId}");
                return (false, null, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving training status for company {companyId}");
                return (false, null, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> DeployModelAsync(Guid companyId, Guid modelId, bool skipUserValidation = false)
        {
            try
            {
                // Chỉ xác thực công ty nếu không bỏ qua xác thực người dùng
                if (!skipUserValidation)
                {
                    // Validate company access
                    await ValidateCompanyAccessAsync(companyId);
                }

                // Get the model to deploy - Cho phép cả model Active và Deployed
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .FirstOrDefaultAsync(cm => cm.Id == modelId &&
                                             cm.CompanyID == companyId &&
                                             !cm.IsDeleted &&
                                             (cm.Status == ModelStatus.Active || cm.Status == ModelStatus.Deployed));

                if (model == null)
                {
                    return (false, "Model not found or not in a deployable state");
                }

                if (model.Status == ModelStatus.Deployed)
                {
                    _logger.LogInformation($"Model {modelId} redeployed successfully for company {companyId}");
                    _rabbitPublisher.PublishModelDeployed(companyId, modelId);

                    return (true, "Model redeployed successfully");
                }

                model.Status = ModelStatus.Deployed;
                companyModelRepository.Update(model);

                // Đặt tất cả các model khác của công ty này về trạng thái Active
                var otherModels = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId &&
                              cm.Id != modelId &&
                              cm.Status == ModelStatus.Deployed)
                    .ToListAsync();

                foreach (var otherModel in otherModels)
                {
                    otherModel.Status = ModelStatus.Active;
                    companyModelRepository.Update(otherModel);
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation($"Model {modelId} deployed successfully for company {companyId}");
                _rabbitPublisher.PublishModelDeployed(companyId, modelId);

                return (true, "Model deployed successfully");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, $"Unauthorized access attempt for company {companyId}");
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deploying model {modelId} for company {companyId}");
                return (false, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, byte[] FileData, string FileName, string Message)> GetModelFileAsync(Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Getting model file for model ID: {modelId}");

                // Tìm model trong database
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .FirstOrDefaultAsync(m => m.Id == modelId && !m.IsDeleted);

                if (model == null)
                {
                    return (false, null, null, "Model not found");
                }

                // Lấy đường dẫn file từ database
                string modelPath = model.ModelPath;
                if (string.IsNullOrEmpty(modelPath))
                {
                    return (false, null, null, "Model path is empty");
                }

                // Tạo tên file theo format company_id_model.pkl
                string fileName = $"{model.Id}_model.pkl";

                // Thử tải từ Azure Blob Storage
                try
                {
                    _logger.LogInformation($"Attempting to download model from Azure Blob Storage. Path: {modelPath}");

                    // Khởi tạo BlobServiceClient
                    BlobServiceClient blobServiceClient = new BlobServiceClient(_azureBlobConnectionString);

                    // Lấy container
                    BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(_azureBlobModelContainer);

                    // Xác định blob name - có thể là đường dẫn đầy đủ hoặc chỉ là tên file
                    string blobName = modelPath;

                    // Nếu là đường dẫn đầy đủ, lấy tên file
                    if (blobName.Contains("/"))
                    {
                        // Nếu đường dẫn bắt đầu bằng tên container, loại bỏ nó
                        if (blobName.StartsWith($"{_azureBlobModelContainer}/"))
                        {
                            blobName = blobName.Substring(_azureBlobModelContainer.Length + 1);
                        }
                    }

                    _logger.LogInformation($"Resolved blob name: {blobName}");

                    // Lấy BlobClient
                    BlobClient blobClient = containerClient.GetBlobClient(blobName);

                    // Kiểm tra sự tồn tại của blob
                    if (await blobClient.ExistsAsync())
                    {
                        // Tải blob
                        using MemoryStream memoryStream = new MemoryStream();
                        await blobClient.DownloadToAsync(memoryStream);
                        byte[] fileData = memoryStream.ToArray();

                        _logger.LogInformation($"Successfully downloaded model from Azure Blob: {blobName}, size: {fileData.Length} bytes");

                        return (true, fileData, fileName, "Model file downloaded from Azure Blob Storage");
                    }
                    else
                    {
                        _logger.LogWarning($"Blob not found in Azure Storage: {blobName}");

                        // Thử tải từ local filesystem nếu không tìm thấy trong Azure
                        return await GetModelFileFromLocalStorage(modelPath, fileName, modelId, model.CompanyID);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error downloading from Azure Blob Storage: {ex.Message}. Falling back to local file system");

                    // Thử tải từ local filesystem nếu có lỗi khi tải từ Azure
                    return await GetModelFileFromLocalStorage(modelPath, fileName, modelId, model.CompanyID);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting model file for model ID: {modelId}");
                return (false, null, null, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, object Data, string Message)> GetModelInfoAsync(Guid modelId)
        {
            try
            {
                _logger.LogInformation($"Getting model info for model ID: {modelId}");

                // Tìm model trong database
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .FirstOrDefaultAsync(m => m.Id == modelId && !m.IsDeleted);

                if (model == null)
                {
                    return (false, null, "Model not found");
                }

                // Tạo response với thông tin về model
                var modelInfo = new
                {
                    modelId = model.Id,
                    modelName = model.ModelName,
                    version = model.Version,
                    status = model.Status.ToString(),
                    modelPath = model.ModelPath,
                    trainedDate = model.TrainedDate,
                    totalFacesCount = model.TotalFacesCount,
                    totalEmployeesCount = model.TotalEmployeesCount,
                    companyId = model.CompanyID
                };

                return (true, modelInfo, "Model information retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting model info for model ID: {modelId}");
                return (false, null, $"An error occurred: {ex.Message}");
            }
        }

        #region Helper Methods

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
        }

        private async Task<Company> ValidateCompanyAccessAsync(Guid companyId)
        {
            var userId = GetCurrentUserId();

            // Verify the company exists
            var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
            var company = await companyRepository.GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                throw new InvalidOperationException("Công ty không được tìm thấy");
            }

            // Check if the user has permission to access this company
            if (IsUserAdmin())
            {
                return company;
            }

            // Check if user is the owner of the organization
            if (company.Organization.UserID == userId)
            {
                return company;
            }

            // Check if user is a member of the organization with appropriate role
            var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == company.OrganizationID &&
                               m.UserId == userId &&
                               m.IsActive &&
                               !m.IsDeleted &&
                               (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                m.MemberRole == OrganizationMemberRole.LocationManager));

            if (isMember)
            {
                return company;
            }

            throw new UnauthorizedAccessException("Bạn không có quyền truy cập vào công ty này");
        }

        // Phương thức hỗ trợ để tải file từ local storage
        private async Task<(bool Success, byte[] FileData, string FileName, string Message)> GetModelFileFromLocalStorage(
            string modelPath, string fileName, Guid modelId, Guid companyId)
        {
            try
            {
                _logger.LogInformation($"Attempting to get model from local file system. Path: {modelPath}");

                // Kiểm tra xem đây là đường dẫn đầy đủ hay chỉ là tên file
                string fullPath;
                if (Path.IsPathRooted(modelPath))
                {
                    fullPath = modelPath;
                }
                else
                {
                    // Nếu là tên file hoặc đường dẫn tương đối, kết hợp với thư mục lưu trữ model
                    fullPath = Path.Combine(_modelStoragePath, modelPath);
                }

                // Nếu file không tồn tại, thử tìm file theo tên company_id_model.pkl
                if (!File.Exists(fullPath))
                {
                    string alternativePath = Path.Combine(_modelStoragePath, $"{companyId}_model.pkl");
                    if (File.Exists(alternativePath))
                    {
                        fullPath = alternativePath;
                        _logger.LogInformation($"Using alternative path for model: {fullPath}");
                    }
                    else
                    {
                        _logger.LogWarning($"Model file not found at path: {fullPath} or alternative path: {alternativePath}");
                        return (false, null, null, "Model file not found on server");
                    }
                }

                // Đọc file
                byte[] fileData = await File.ReadAllBytesAsync(fullPath);

                _logger.LogInformation($"Successfully read model file from local storage: {fileName}, size: {fileData.Length} bytes");

                return (true, fileData, fileName, "Model file retrieved from local storage");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error reading model file from local storage: {ex.Message}");
                return (false, null, null, $"Error reading model file: {ex.Message}");
            }
        }

        private ClaimsPrincipal GetAuthenticatedUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null || !user.Identity.IsAuthenticated)
            {
                _logger.LogWarning("User is null or not authenticated");
                throw new UnauthorizedAccessException("User not authenticated");
            }
            return user;
        }

        private bool IsUserAdmin()
        {
            try
            {
                var user = GetAuthenticatedUser();
                return user.IsInRole("ADMIN");
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public async Task<(bool Success, string Message, Guid? CompanyModelId)> RetryTrainingAsync(Guid companyId, string modelVersion = "1.0")
        {
            try
            {
                _logger.LogInformation($"Retrying training for company {companyId}");

                // Reset các EmployeeFace đang bị kẹt ở trạng thái PendingTraining
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var pendingFaces = await employeeFaceRepository.GetQueryable()
                    .Include(f => f.Employee)
                    .Where(f => f.Employee.CompanyID == companyId &&
                                f.Status == FaceStatus.PendingTraining &&
                                !f.IsDeleted)
                    .ToListAsync();

                if (!pendingFaces.Any())
                {
                    _logger.LogInformation($"No pending faces to reset for retry in company {companyId}");
                }

                foreach (var face in pendingFaces)
                {
                    face.Status = FaceStatus.Active;
                    face.IsTrainedInModel = false;
                    employeeFaceRepository.Update(face);
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation($"Reset {pendingFaces.Count} pending faces for company {companyId}");

                // Sau khi reset, gọi lại StartTrainingAsync
                return await StartTrainingAsync(companyId, modelVersion, skipUserValidation: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrying training for company {companyId}");
                return (false, $"An error occurred while retrying training: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message)> UpdateModelInfoAsync(Guid modelId, string modelName, string version)
        {
            try
            {
                var modelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await modelRepository.GetQueryable()
                    .FirstOrDefaultAsync(m => m.Id == modelId && !m.IsDeleted);

                if (model == null)
                {
                    return (false, "Không tìm thấy model để cập nhật");
                }

                model.ModelName = modelName;
                model.Version = version;
                modelRepository.Update(model);
                await _unitOfWork.SaveChangesAsync();

                return (true, "Cập nhật model thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật model");
                return (false, $"Đã có lỗi xảy ra: {ex.Message}");
            }
        }
        #endregion
    }
}