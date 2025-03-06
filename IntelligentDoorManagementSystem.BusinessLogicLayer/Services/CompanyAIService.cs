using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    public class CompanyAIService : ICompanyAIService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CompanyAIService> _logger;

        public CompanyAIService(
            IUnitOfWork unitOfWork,
            ILogger<CompanyAIService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<(bool Success, string Message, Guid? CompanyModelId)> StartTrainingAsync(Guid companyId, Guid userId)
        {
            try
            {
                // Verify the company exists
                var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
                var company = await companyRepository.GetQueryable()
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

                if (company == null)
                {
                    return (false, "Company not found", null);
                }

                // Check if the user has permission to access this company
                if (company.Organization.UserID != userId)
                {
                    return (false, "You don't have permission to access this company", null);
                }

                // Check if there are faces waiting for training
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var hasFacesToTrain = await employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .AnyAsync(ef => ef.Employee.CompanyID == companyId &&
                                  ef.Status == FaceStatus.Active &&
                                  !ef.IsTrainedInModel);

                if (!hasFacesToTrain)
                {
                    return (false, "No face images ready for training. Please upload and approve face images first.", null);
                }

                // Mark faces as pending training
                var facesToTrain = await employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .Where(ef => ef.Employee.CompanyID == companyId &&
                                ef.Status == FaceStatus.Active &&
                                !ef.IsTrainedInModel)
                    .ToListAsync();

                foreach (var face in facesToTrain)
                {
                    face.Status = FaceStatus.PendingTraining;
                    employeeFaceRepository.Update(face);
                }

                // Create a pending company model record
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var companyModel = new CompanyModel
                {
                    Id = Guid.NewGuid(),
                    CompanyID = companyId,
                    ModelName = $"FaceRecognition_{DateTime.UtcNow:yyyyMMdd}",
                    Version = "1.0",
                    ModelPath = string.Empty,
                    Status = ModelStatus.Training,
                    TrainedDate = DateTime.UtcNow,
                    TrainingMetrics = string.Empty,
                    TotalFacesCount = 0,
                    TotalEmployeesCount = 0,
                    CreatedDate = DateTime.UtcNow,
                    IsDeleted = false
                };

                await companyModelRepository.AddAsync(companyModel);
                await _unitOfWork.SaveChangesAsync();

                return (true, "AI Training process initiated successfully", companyModel.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error starting training for company {companyId}");
                return (false, $"An error occurred: {ex.Message}", null);
            }
        }

        public async Task<bool> UpdateTrainingProgressAsync(string companyId, int progress)
        {
            try
            {
                if (!Guid.TryParse(companyId, out Guid companyGuid))
                {
                    _logger.LogError($"Invalid company ID format: {companyId}");
                    return false;
                }

                // Find the latest model in training status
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
                    return false;
                }

                // Here you could update a progress field if added to the CompanyModel entity
                // For now, just log the progress
                _logger.LogInformation($"Training progress for company {companyId}: {progress}%");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating training progress for company {companyId}");
                return false;
            }
        }

        public async Task<bool> CompleteTrainingAsync(string companyId, string trainingResult)
        {
            try
            {
                if (!Guid.TryParse(companyId, out Guid companyGuid))
                {
                    _logger.LogError($"Invalid company ID format: {companyId}");
                    return false;
                }

                // Parse training result
                var result = JsonSerializer.Deserialize<TrainingResult>(trainingResult);

                // Update face statuses
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                foreach (var faceResult in result.FaceResults)
                {
                    try
                    {
                        var faceId = Guid.Parse(faceResult.FaceId);
                        var face = await employeeFaceRepository.GetById(faceId);
                        if (face != null)
                        {
                            face.Status = faceResult.Success ? FaceStatus.Active : FaceStatus.Failed;
                            face.IsTrainedInModel = faceResult.Success;
                            employeeFaceRepository.Update(face);
                        }
                    }
                    catch (Exception faceEx)
                    {
                        _logger.LogError(faceEx, $"Error updating face {faceResult.FaceId}");
                        // Continue processing other faces
                    }
                }

                // Find and update company model
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyGuid &&
                              cm.Status == ModelStatus.Training &&
                              !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (model != null)
                {
                    model.Status = ModelStatus.Active;
                    model.ModelPath = result.ModelPath;
                    model.TrainingMetrics = result.Metrics;
                    model.TotalFacesCount = result.TotalFacesCount;
                    model.TotalEmployeesCount = result.TotalEmployeesCount;
                    companyModelRepository.Update(model);
                }
                else
                {
                    // If no existing model in training status was found, create a new one
                    var newModel = new CompanyModel
                    {
                        Id = Guid.NewGuid(),
                        CompanyID = companyGuid,
                        ModelName = $"FaceRecognition_{DateTime.UtcNow:yyyyMMdd}",
                        Version = result.ModelVersion,
                        ModelPath = result.ModelPath,
                        Status = ModelStatus.Active,
                        TrainedDate = DateTime.UtcNow,
                        TrainingMetrics = result.Metrics,
                        TotalFacesCount = result.TotalFacesCount,
                        TotalEmployeesCount = result.TotalEmployeesCount,
                        CreatedDate = DateTime.UtcNow,
                        IsDeleted = false
                    };

                    await companyModelRepository.AddAsync(newModel);
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogInformation($"Training completed successfully for company {companyId}");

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
                if (!Guid.TryParse(companyId, out Guid companyGuid))
                {
                    _logger.LogError($"Invalid company ID format: {companyId}");
                    return false;
                }

                // Find active training model
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var model = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyGuid &&
                              cm.Status == ModelStatus.Training &&
                              !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (model != null)
                {
                    // Mark model as failed
                    model.Status = ModelStatus.Failed;
                    model.TrainingMetrics = JsonSerializer.Serialize(new { error = errorMessage });
                    companyModelRepository.Update(model);
                }

                // Reset faces that were in pending training
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var pendingFaces = await employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .Where(ef => ef.Employee.CompanyID == companyGuid &&
                              ef.Status == FaceStatus.PendingTraining)
                    .ToListAsync();

                foreach (var face in pendingFaces)
                {
                    face.Status = FaceStatus.Active; // Reset to active, ready for next training attempt
                    face.IsTrainedInModel = false;
                    employeeFaceRepository.Update(face);
                }

                await _unitOfWork.SaveChangesAsync();
                _logger.LogWarning($"Training failed for company {companyId}: {errorMessage}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error handling training error for company {companyId}");
                return false;
            }
        }

        public async Task<(bool Success, object Data, string Message)> GetCompanyModelsAsync(Guid companyId, Guid userId)
        {
            try
            {
                // Verify the company exists
                var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
                var company = await companyRepository.GetQueryable()
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

                if (company == null)
                {
                    return (false, null, "Company not found");
                }

                // Check if the user has permission
                if (company.Organization.UserID != userId)
                {
                    return (false, null, "You don't have permission to access this company");
                }

                // Get all models for this company
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var models = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId && !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .ToListAsync();

                return (true, models, "Models retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving models for company {companyId}");
                return (false, null, $"An error occurred: {ex.Message}");
            }
        }

        public async Task<(bool Success, object Data, string Message)> GetTrainingStatusAsync(Guid companyId, Guid userId)
        {
            try
            {
                // Verify the company exists
                var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
                var company = await companyRepository.GetById(companyId);
                if (company == null || company.IsDeleted)
                {
                    return (false, null, "Company not found");
                }

                // Check if the user has permission
                var organizationRepository = _unitOfWork.GetRepositoryByEntity<Organization>();
                var organization = await organizationRepository.GetById(company.OrganizationID);
                if (organization == null || organization.UserID != userId)
                {
                    return (false, null, "You don't have permission to access this company");
                }

                // Get latest model for this company
                var companyModelRepository = _unitOfWork.GetRepositoryByEntity<CompanyModel>();
                var latestModel = await companyModelRepository.GetQueryable()
                    .Where(cm => cm.CompanyID == companyId && !cm.IsDeleted)
                    .OrderByDescending(cm => cm.TrainedDate)
                    .FirstOrDefaultAsync();

                if (latestModel == null)
                {
                    return (true, new { hasActiveTraining = false }, "No training history found");
                }

                // If the latest model is in training status
                var isTraining = latestModel.Status == ModelStatus.Training;

                return (true, new
                {
                    hasActiveTraining = isTraining,
                    latestModel = new
                    {
                        id = latestModel.Id,
                        status = latestModel.Status.ToString(),
                        trainedDate = latestModel.TrainedDate,
                        totalFaces = latestModel.TotalFacesCount,
                        totalEmployees = latestModel.TotalEmployeesCount
                    }
                }, "Training status retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving training status for company {companyId}");
                return (false, null, $"An error occurred: {ex.Message}");
            }
        }
    }

    // DTOs for training results
    public class TrainingResult
    {
        public string ModelVersion { get; set; }
        public string ModelPath { get; set; }
        public string Metrics { get; set; }
        public int TotalFacesCount { get; set; }
        public int TotalEmployeesCount { get; set; }
        public List<FaceTrainingResult> FaceResults { get; set; }
    }

    public class FaceTrainingResult
    {
        public string FaceId { get; set; }
        public bool Success { get; set; }
    }
}