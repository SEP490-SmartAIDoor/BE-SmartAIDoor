using AutoMapper;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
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
        private const int MaxFileSizeInBytes = 1 * 1024 * 1024; // 1MB

        public EmployeeFaceService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IConfiguration configuration,
            ILogger<EmployeeFaceService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            var connectionString = configuration["AzureStorage:ConnectionString"];
            _containerName = configuration["AzureStorage:TrainingImagesContainer"];
            _blobServiceClient = new BlobServiceClient(connectionString);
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
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("Employee not found or has been deleted!");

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
                    var blobPath = $"{employee.CompanyID}/enroll/{employeeId}/{fileName}";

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
                        FaceData = "testdata",
                        Quality = FaceQuality.Unknown,
                        Status = FaceStatus.PendingTraining,
                        IsTrainedInModel = false,
                        ValidFrom = DateTime.UtcNow,
                        ValidTo = DateTime.UtcNow.AddDays(30),
                        CreatedDate = DateTime.UtcNow,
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
            var repository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
            var face = await repository.GetById(faceId);
            if (face == null || face.IsDeleted)
                return BaseResponse<EmployeeFaceResponse>.ErrorResult("Employee face not found or has been deleted!");

            face.Status = newStatus;
            repository.Update(face);
            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<EmployeeFaceResponse>(face);
            return BaseResponse<EmployeeFaceResponse>.SuccessResult(response, "Employee face status updated successfully");
        }
    }
}