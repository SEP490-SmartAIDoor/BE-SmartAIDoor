using AutoMapper;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;

namespace BusinessLogicLayer.Services
{
    public class EmployeeFaceService : IEmployeeFaceService
    {
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _unitOfWork;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _containerName;
        private readonly ILogger<EmployeeFaceService> _logger;
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png" };
        private const int MaxFileSizeInBytes = 2 * 1024 * 1024; // 2MB
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IScheduledTrainingService _scheduledTrainingService;
        private readonly IMessageQueueService _messageQueueService;
        private readonly IDistributedCache _cache;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public EmployeeFaceService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IConfiguration configuration,
            ILogger<EmployeeFaceService> logger,
            IHttpContextAccessor httpContextAccessor,
            IScheduledTrainingService scheduledTrainingService,
            IMessageQueueService messageQueueService,
            IDistributedCache cache,
            IEmailService emailService
        )
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _scheduledTrainingService = scheduledTrainingService;
            _messageQueueService = messageQueueService;

            var connectionString = configuration["AzureStorage:ConnectionString"];
            _containerName = configuration["AzureStorage:TrainingImagesContainer"];
            _blobServiceClient = new BlobServiceClient(connectionString);

            _cache = cache;
            _emailService = emailService;
            _configuration = configuration;
        }

        private bool IsValidImage(IFormFile file)
        {
            if (file.Length > MaxFileSizeInBytes)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return _allowedExtensions.Contains(extension);
        }

        public async Task<BaseResponse<List<EmployeeFaceResponse>>> UploadEmployeeFacesAsync(
            Guid employeeId,
            EmployeeFaceUploadRequest request)
        {
            try
            {
                var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
                var employee = await employeeRepository.GetQueryable()
                    .Include(e => e.Company)
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.IsDeleted)
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Employee not found or has been deleted!");

                if (request.FaceImages == null || !request.FaceImages.Any())
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("No face images provided!");

                var invalidFiles = request.FaceImages
                    .Where(file => !IsValidImage(file))
                    .Select(file => file.FileName)
                    .ToList();

                if (invalidFiles.Any())
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        $"Invalid files detected: {string.Join(", ", invalidFiles)}. " +
                        $"Files must be JPG, JPEG, or PNG format and less than 1MB in size.");
                }

                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
                await containerClient.CreateIfNotExistsAsync();

                var uploadedFaces = new List<EmployeeFaceResponse>();
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

                foreach (var faceImage in request.FaceImages)
                {
                    var fileExtension = Path.GetExtension(faceImage.FileName).ToLowerInvariant();
                    // Tạo Face ID và dùng nó làm tên file
                    var faceId = Guid.NewGuid();
                    var fileName = $"{faceId}{fileExtension}";
                    var blobPath = $"{employee.CompanyID}/waiting-approval/{employeeId}/{fileName}";

                    _logger.LogInformation($"Creating blob at path: {blobPath}");

                    var blobClient = containerClient.GetBlobClient(blobPath);
                    await using var stream = faceImage.OpenReadStream();

                    var blobUploadOptions = new BlobUploadOptions
                    {
                        HttpHeaders = new BlobHttpHeaders
                        {
                            ContentType = faceImage.ContentType
                        }
                    };

                    await blobClient.UploadAsync(stream, blobUploadOptions);

                    stream.Position = 0;
                    var imageHash = await CalculateImageHashAsync(stream);

                    var employeeFace = new EmployeeFace
                    {
                        // Sử dụng faceId đã tạo
                        Id = faceId,
                        EmployeeID = employeeId,
                        FaceImageURL = blobClient.Uri.ToString(),
                        ImageHash = imageHash,
                        Quality = FaceQuality.Unknown,
                        Status = FaceStatus.WaitingApproval,
                        IsTrainedInModel = false,
                        ValidFrom = DateTime.Now,
                        ValidTo = DateTime.Now.AddDays(30),
                        CreatedDate = DateTime.Now,
                        IsDeleted = false
                    };

                    await employeeFaceRepository.AddAsync(employeeFace);
                    var response = _mapper.Map<EmployeeFaceResponse>(employeeFace);
                    uploadedFaces.Add(response);
                }

                // Save all changes after all files are processed
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<List<EmployeeFaceResponse>>.SuccessResult(
                    uploadedFaces,
                    $"Successfully uploaded {uploadedFaces.Count} employee face(s)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading employee faces");
                return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    $"Error uploading employee faces: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        private async Task<string> CalculateImageHashAsync(Stream stream)
        {
            using var md5 = MD5.Create();
            stream.Position = 0;
            var hash = await md5.ComputeHashAsync(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        public async Task<BaseResponse<List<EmployeeFaceResponse>>> GetEmployeeFacesAsync(Guid employeeId)
        {
            try
            {
                //// Kiểm tra quyền truy cập (Chỉ Owner và Admin)
                //if (!await HasAccessPermission(employeeId))
                //{
                //    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("Bạn không có quyền truy cập thông tin nhân viên này");
                //}

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var faces = await employeeFaceRepository.GetQueryable()
                    .Where(ef => ef.EmployeeID == employeeId && !ef.IsDeleted)
                    .OrderByDescending(ef => ef.CreatedDate)
                    .ToListAsync();

                var response = _mapper.Map<List<EmployeeFaceResponse>>(faces);
                return BaseResponse<List<EmployeeFaceResponse>>.SuccessResult(
                    response,
                    "Employee faces retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving employee faces");
                return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    $"Error retrieving employee faces: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        public async Task<BaseResponse<EmployeeFaceResponse>> UpdateFaceStatusAsync(Guid faceId, FaceStatus newStatus)
        {
            try
            {
                var repository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var face = await repository.GetQueryable()
                    .Include(f => f.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                    .FirstOrDefaultAsync(f => f.Id == faceId);

                if (face == null || face.IsDeleted)
                    return BaseResponse<EmployeeFaceResponse>.ErrorResult(
                        "Employee face not found or has been deleted!");

                // Kiểm tra quyền truy cập (Chỉ Owner và Admin)
                if (!await HasAccessPermission(face.EmployeeID))
                {
                    return BaseResponse<EmployeeFaceResponse>.ErrorResult(
                        "Bạn không có quyền cập nhật thông tin khuôn mặt nhân viên này. Chỉ Admin, Chủ sở hữu tổ chức hoặc Quản lý công ty mới có quyền này.");
                }

                face.Status = newStatus;
                repository.Update(face);
                await _unitOfWork.SaveChangesAsync();

                var response = _mapper.Map<EmployeeFaceResponse>(face);
                return BaseResponse<EmployeeFaceResponse>.SuccessResult(response,
                    "Employee face status updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating face status");
                return BaseResponse<EmployeeFaceResponse>.ErrorResult(
                    $"Error updating face status: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        public async Task<BaseListResponse<EmployeeFaceResponse>> GetAllEmployeeFacesPagingAsync(
            int pageNumber,
            int pageSize,
            string sortColumn,
            bool sortDescending,
            FaceStatus? status = null,
            DateTime? validFrom = null,
            DateTime? validTo = null,
            Guid? employeeID = null)
        {
            try
            {
                var isAdmin = await IsUserAdmin();
                var currentUserId = GetCurrentUserId();

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

                // Bắt đầu với truy vấn cơ bản
                var query = employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                    .Where(ef => !ef.IsDeleted);

                // Nếu không phải admin, chỉ lấy các face của employee thuộc công ty mà người dùng sở hữu
                if (!isAdmin)
                {
                    query = query.Where(ef => ef.Employee.Company.Organization.UserID == currentUserId);
                }

                // Lọc theo employeeID nếu có
                if (employeeID.HasValue)
                {
                    // Nếu có employeeID, kiểm tra quyền truy cập
                    if (!isAdmin)
                    {
                        var hasAccess = await query
                            .AnyAsync(ef => ef.EmployeeID == employeeID.Value &&
                                            ef.Employee.Company.Organization.UserID == currentUserId);

                        if (!hasAccess)
                        {
                            return BaseListResponse<EmployeeFaceResponse>.ErrorResult(
                                "Bạn không có quyền truy cập thông tin nhân viên này. Chỉ Admin, Chủ sở hữu tổ chức hoặc Quản lý công ty mới có quyền này.");
                        }
                    }

                    query = query.Where(ef => ef.EmployeeID == employeeID.Value);
                }

                // Lọc theo status nếu có
                if (status.HasValue)
                {
                    query = query.Where(ef => ef.Status == status.Value);
                }

                // Lọc theo ValidFrom nếu có
                if (validFrom.HasValue)
                {
                    query = query.Where(ef => ef.ValidFrom >= validFrom.Value);
                }

                // Lọc theo ValidTo nếu có
                if (validTo.HasValue)
                {
                    query = query.Where(ef => ef.ValidTo <= validTo.Value);
                }

                // Đếm tổng số bản ghi
                var totalCount = await query.CountAsync();

                // Áp dụng sắp xếp
                query = ApplySorting(query, sortColumn, sortDescending);

                // Áp dụng phân trang
                var faces = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Map sang DTO
                var faceResponses = _mapper.Map<List<EmployeeFaceResponse>>(faces);

                // Trả về kết quả
                return BaseListResponse<EmployeeFaceResponse>.SuccessResult(
                    faceResponses,
                    totalCount,
                    pageSize,
                    pageNumber,
                    "Employee faces retrieved successfully"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving employee faces with paging");
                return BaseListResponse<EmployeeFaceResponse>.ErrorResult(
                    $"Error retrieving employee faces: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        public async Task<BaseResponse<EmployeeFacesStatusResponse>> GetEmployeeFacesStatusAsync(Guid employeeId)
        {
            try
            {
                var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
                var employee = await employeeRepository.GetQueryable()
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.IsDeleted)
                    return BaseResponse<EmployeeFacesStatusResponse>.ErrorResult(
                        "Employee not found or has been deleted!");

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var faces = await employeeFaceRepository.GetQueryable()
                    .Where(ef => ef.EmployeeID == employeeId && !ef.IsDeleted && ef.Status != FaceStatus.Inactive)
                    .OrderByDescending(ef => ef.CreatedDate)
                    .ToListAsync();

                if (!faces.Any())
                    return BaseResponse<EmployeeFacesStatusResponse>.SuccessResult(
                        new EmployeeFacesStatusResponse
                        {
                            EmployeeId = employeeId,
                            Faces = new List<EmployeeFaceResponse>(),
                            Status = EmployeeFacesStatus.INACTIVE
                        },
                        "No face images found for this employee");

                var response = _mapper.Map<List<EmployeeFaceResponse>>(faces);
                var statusResponse = new EmployeeFacesStatusResponse
                {
                    EmployeeId = employeeId,
                    Faces = response,
                    Status = DetermineOverallStatus(faces),
                };

                return BaseResponse<EmployeeFacesStatusResponse>.SuccessResult(
                    statusResponse,
                    "Employee faces and status retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving employee faces status");
                return BaseResponse<EmployeeFacesStatusResponse>.ErrorResult(
                    $"Error retrieving employee faces status: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        public async Task<BaseResponse<List<EmployeeFaceResponse>>> ApproveOrDeclineEmployeeFacesAsync(
            Guid employeeId,
            FaceStatus status,
            string? declineReason = null)
        {
            try
            {
                if (!await HasAccessPermission(employeeId))
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Bạn không có quyền phê duyệt/từ chối khuôn mặt cho nhân viên này. Chỉ Admin, Chủ sở hữu tổ chức hoặc Quản lý công ty mới có quyền này.");
                }

                if (status != FaceStatus.Active && status != FaceStatus.Failed)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Status must be either Active (approve) or Failed (decline)");
                }

                var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
                var employee = await employeeRepository.GetQueryable()
                    .Include(e => e.Company)
                    .ThenInclude(e => e.Organization)
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.IsDeleted)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Employee not found or has been deleted!");
                }

                // Kiểm tra subscription đang hoạt động
                var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                    .Include(c => c.Orders.Where(o => o.OrderStatus == OrderStatus.COMPLETED && !o.IsDeleted))
                    .ThenInclude(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .FirstOrDefaultAsync(c => c.Id == employee.CompanyID);

                if (company == null)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("Không tìm thấy thông tin công ty!");
                }

                var activeOrder = company.Orders
                    .OrderByDescending(o => o.CreatedDate)
                    .FirstOrDefault();

                if (activeOrder == null)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Công ty chưa có gói dịch vụ hoạt động!");
                }

                var subscription = activeOrder.OrderSubscriptions?.FirstOrDefault()?.Subscription;
                if (subscription == null)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Không tìm thấy thông tin gói dịch vụ!");
                }

                var deviceRepository = _unitOfWork.GetRepositoryByEntity<Device>();
                var assignedDevices = await deviceRepository.GetQueryable()
                    .AnyAsync(d => d.CompanyID == company.Id &&
                                   !d.IsDeleted &&
                                   d.Status == DeviceStatus.INSTALLED &&
                                   d.GateDevices.Any(gd => !gd.IsDeleted));

                if (!assignedDevices)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Vui lòng gắn ít nhất một thiết bị vào cổng trước khi phê duyệt khuôn mặt nhân viên!");
                }

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var facesToUpdate = await employeeFaceRepository.GetQueryable()
                    .Where(ef => ef.EmployeeID == employeeId &&
                                 ef.Status == FaceStatus.WaitingApproval &&
                                 !ef.IsDeleted)
                    .ToListAsync();

                if (!facesToUpdate.Any())
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "No faces waiting for approval found for this employee");
                }

                var updatedFaces = new List<EmployeeFaceResponse>();
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);

                foreach (var face in facesToUpdate)
                {
                    try
                    {
                        // Lấy đường dẫn blob hiện tại
                        Uri currentUri = new Uri(face.FaceImageURL);
                        string blobName = currentUri.Segments.Last();

                        // Lấy đường dẫn tương đối trong container
                        string currentBlobPath = currentUri.AbsolutePath.TrimStart('/');
                        // Bỏ qua tên container ở đầu đường dẫn
                        currentBlobPath = currentBlobPath.Substring(currentBlobPath.IndexOf('/') + 1);

                        // Lấy đối tượng blob nguồn
                        var sourceBlob = containerClient.GetBlobClient(currentBlobPath);

                        // Kiểm tra xem blob có tồn tại không TRƯỚC khi thực hiện bất kỳ thao tác nào
                        bool blobExists = await sourceBlob.ExistsAsync();

                        if (!blobExists)
                        {
                            _logger.LogWarning($"Blob does not exist at path: {currentBlobPath}");
                            // Cập nhật trạng thái mà không di chuyển blob
                            face.Status = status;
                            employeeFaceRepository.Update(face);
                            var response = _mapper.Map<EmployeeFaceResponse>(face);
                            updatedFaces.Add(response);
                            continue;
                        }

                        if (status == FaceStatus.Active)
                        {
                            // Tạo đường dẫn mới thay thế waiting-approval bằng enroll
                            string newBlobPath = currentBlobPath.Replace("waiting-approval", "enroll");
                            var targetBlob = containerClient.GetBlobClient(newBlobPath);

                            // Bắt đầu sao chép blob
                            var copyOperation = await targetBlob.StartCopyFromUriAsync(sourceBlob.Uri);

                            // Chờ cho đến khi quá trình sao chép hoàn tất
                            BlobProperties properties = await targetBlob.GetPropertiesAsync();
                            int retryCount = 0;
                            int maxRetries = 10; // Số lần thử lại tối đa
                            int delayMs = 500; // Thời gian chờ giữa các lần thử

                            while (properties.CopyStatus == CopyStatus.Pending && retryCount < maxRetries)
                            {
                                await Task.Delay(delayMs);
                                properties = await targetBlob.GetPropertiesAsync();
                                retryCount++;
                            }

                            if (properties.CopyStatus == CopyStatus.Success)
                            {
                                // Xóa blob nguồn chỉ khi đã sao chép thành công
                                try
                                {
                                    // Kiểm tra lại lần nữa để đảm bảo rằng blob đích đã tồn tại trước khi xóa nguồn
                                    bool targetExists = await targetBlob.ExistsAsync();
                                    if (targetExists)
                                    {
                                        await sourceBlob.DeleteIfExistsAsync();
                                        face.FaceImageURL = targetBlob.Uri.ToString();
                                        _logger.LogInformation(
                                            $"Successfully moved blob from {currentBlobPath} to {newBlobPath}");
                                    }
                                    else
                                    {
                                        _logger.LogWarning(
                                            $"Target blob does not exist after copy operation: {newBlobPath}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex,
                                        $"Error deleting source blob {currentBlobPath} after successful copy");
                                }
                            }
                            else
                            {
                                _logger.LogError(
                                    $"Failed to copy blob {currentBlobPath} to {newBlobPath}. Status: {properties.CopyStatus}");
                            }
                        }
                        // Trường hợp decline, không cần di chuyển ảnh, chỉ cập nhật trạng thái

                        // Cập nhật trạng thái của face
                        face.Status = status;
                        employeeFaceRepository.Update(face);

                        var faceResponse = _mapper.Map<EmployeeFaceResponse>(face);
                        updatedFaces.Add(faceResponse);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error processing face ID {face.Id}");
                        // Tiếp tục xử lý face tiếp theo thay vì dừng toàn bộ quy trình
                    }
                }

                // Lưu thay đổi vào database
                await _unitOfWork.SaveChangesAsync();

                // Nếu ảnh được duyệt (status = Active), lên lịch train model sau 30 phút
                if (status == FaceStatus.Active && employee.CompanyID != Guid.Empty && updatedFaces.Any())
                {
                    try
                    {
                        _scheduledTrainingService.ScheduleTraining(employee.CompanyID);

                        _logger.LogInformation(
                            $"[RabbitMQ] Training request published for company {employee.CompanyID}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            $"[RabbitMQ] Failed to publish training request for company {employee.CompanyID}");
                    }
                }

                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (status == FaceStatus.Active)
                        {
                            await _emailService.SendEmployeeFaceApprovalEmailAsync(
                                employee.EmployeeEmail,
                                employee.EmployeeName,
                                employee.Company.Organization.OrganizationName,
                                employee.Company.CompanyName);
                        }
                        else // FaceStatus.Failed
                        {
                            await _emailService.SendEmployeeFaceRejectEmailAsync(
                                employee.EmployeeEmail,
                                employee.EmployeeName,
                                employee.Company.Organization.OrganizationName,
                                employee.Company.CompanyName,
                                declineReason);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error sending employee face status email");
                    }
                });

                string actionName = status == FaceStatus.Active ? "approved" : "declined";
                return BaseResponse<List<EmployeeFaceResponse>>.SuccessResult(
                    updatedFaces,
                    $"Successfully {actionName} {updatedFaces.Count} employee face(s)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    $"Error {(status == FaceStatus.Active ? "approving" : "declining")} employee faces");
                return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    $"Error processing employee faces: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }

        private EmployeeFacesStatus DetermineOverallStatus(List<EmployeeFace> faces)
        {
            if (faces.Any(f => f.Status == FaceStatus.WaitingApproval))
            {
                return EmployeeFacesStatus.WAITING_APPROVAL;
            }

            if (faces.All(f => f.Status == FaceStatus.PendingTraining ||
                               f.Status == FaceStatus.Active))
            {
                return EmployeeFacesStatus.APPROVED;
            }

            if (faces.Any(f => f.Status == FaceStatus.Failed))
            {
                return EmployeeFacesStatus.FAILED;
            }

            if (faces.Any(f => f.Status == FaceStatus.Inactive))
            {
                return EmployeeFacesStatus.FAILED;
            }

            return EmployeeFacesStatus.WAITING_APPROVAL;
        }

        private IQueryable<EmployeeFace> ApplySorting(
            IQueryable<EmployeeFace> query,
            string sortColumn,
            bool sortDescending)
        {
            switch (sortColumn.ToLower())
            {
                case "createddate":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.CreatedDate)
                        : query.OrderBy(ef => ef.CreatedDate);
                case "validfrom":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.ValidFrom)
                        : query.OrderBy(ef => ef.ValidFrom);
                case "validto":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.ValidTo)
                        : query.OrderBy(ef => ef.ValidTo);
                case "status":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.Status)
                        : query.OrderBy(ef => ef.Status);
                case "quality":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.Quality)
                        : query.OrderBy(ef => ef.Quality);
                case "istrainedinmodel":
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.IsTrainedInModel)
                        : query.OrderBy(ef => ef.IsTrainedInModel);
                default:
                    return sortDescending
                        ? query.OrderByDescending(ef => ef.CreatedDate)
                        : query.OrderBy(ef => ef.CreatedDate);
            }
        }

        /// <summary>
        /// Kiểm tra quyền truy cập nhân viên (chỉ cho Owner và Admin)
        /// </summary>
        private async Task<bool> HasAccessPermission(Guid? employeeId)
        {
            try
            {
                var isAdmin = await IsUserAdmin();
                if (isAdmin)
                {
                    return true;
                }

                var currentUserId = GetCurrentUserId();

                // Kiểm tra xem người dùng có phải là chủ sở hữu không
                var employee = await _unitOfWork.GetRepositoryByEntity<Employee>().GetQueryable()
                    .Include(e => e.Company)
                    .ThenInclude(c => c.Organization)
                    .FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);

                if (employee == null)
                {
                    return false;
                }

                // Nếu người dùng là owner của tổ chức
                if (employee.Company.Organization.UserID == currentUserId)
                {
                    return true;
                }

                // Kiểm tra xem người dùng có phải là Company Manager của tổ chức này không
                var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(om => om.UserId == currentUserId
                                    && om.OrganizationId == employee.Company.OrganizationID
                                    && om.MemberRole == OrganizationMemberRole.CompanyManager
                                    && om.IsActive);

                return isCompanyManager;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking access permission");
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra người dùng hiện tại có phải là admin hay không
        /// </summary>
        private async Task<bool> IsUserAdmin()
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                var userRoles = await _unitOfWork.GetRepositoryByEntity<UserRole>().GetQueryable()
                    .Include(ur => ur.Role)
                    .Where(ur => ur.UserID == currentUserId)
                    .Select(ur => ur.Role.RoleName)
                    .ToListAsync();

                return userRoles.Any(r => r.Equals("ADMIN", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy ID của người dùng hiện tại
        /// </summary>
        private Guid GetCurrentUserId()
        {
            var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
                .FirstOrDefault(c => c.Type == "uid");

            if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
            {
                _logger.LogWarning("User ID not found in claims");
                throw new UnauthorizedAccessException("User ID not found");
            }

            return userId;
        }

        public async Task InvalidateExpiredFacesAsync()
        {
            var now = DateTime.Now;
            var repo = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
            // Load luôn Employee → Company → Organization
            var expiredFaces = await repo.GetQueryable()
                .Include(f => f.Employee)
                .ThenInclude(e => e.Company)
                .ThenInclude(c => c.Organization)
                .Where(f =>
                    !f.IsDeleted &&
                    f.Status != FaceStatus.Inactive &&
                    (f.ValidTo < now || f.ValidFrom > now))
                .ToListAsync();

            if (!expiredFaces.Any())
                return;

            var container = _blobServiceClient.GetBlobContainerClient(_containerName);
            using var sem = new SemaphoreSlim(10);

            // 1. Di chuyển blob & mark Inactive
            var tasks = expiredFaces.Select(async face =>
            {
                await sem.WaitAsync();
                try
                {
                    face.Status = FaceStatus.Inactive;

                    // Lấy segments: ["", "container", "enroll", "..."]
                    var uri = new Uri(face.FaceImageURL);
                    var segs = uri.AbsolutePath
                        .Split('/', StringSplitOptions.RemoveEmptyEntries);
                    // Chỉ xử lý khi thư mục là "enroll"
                    if (segs.Length >= 3 && segs[2].Equals("enroll", StringComparison.OrdinalIgnoreCase))
                    {
                        var relative = string.Join('/', segs.Skip(1));
                        var newPath = relative.Replace("enroll/", "expired/", StringComparison.OrdinalIgnoreCase);

                        var src = container.GetBlobClient(relative);
                        if (await src.ExistsAsync())
                        {
                            var tgt = container.GetBlobClient(newPath);
                            await tgt.StartCopyFromUriAsync(src.Uri);

                            // Chờ một chút cho copy
                            var sw = Stopwatch.StartNew();
                            while (sw.Elapsed < TimeSpan.FromSeconds(5))
                            {
                                var p = await tgt.GetPropertiesAsync();
                                if (p.Value.CopyStatus != CopyStatus.Pending) break;
                                await Task.Delay(200);
                            }

                            var final = await tgt.GetPropertiesAsync();
                            if (final.Value.CopyStatus == CopyStatus.Success)
                            {
                                await src.DeleteIfExistsAsync();
                                face.FaceImageURL = tgt.Uri.ToString();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error invalidating face {face.Id}");
                }
                finally
                {
                    sem.Release();
                }
            });

            await Task.WhenAll(tasks);
            // Lưu status + URL mới
            await _unitOfWork.SaveChangesAsync();

            // 2. Gửi email notify từng employee
            var emailTasks = expiredFaces.Select(face =>
                _emailService.SendEmployeeFaceExpiredEmailAsync(
                    face.Employee.EmployeeEmail,
                    face.Employee.EmployeeName,
                    face.Employee.Company.Organization.OrganizationName,
                    face.Employee.Company.CompanyName));
            // fire-and-forget
            _ = Task.WhenAll(emailTasks);
        }
    }
}