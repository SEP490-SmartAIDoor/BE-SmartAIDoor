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

        public EmployeeFaceService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IConfiguration configuration,
            ILogger<EmployeeFaceService> logger,
            IHttpContextAccessor httpContextAccessor,
            IScheduledTrainingService scheduledTrainingService
            )
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            var connectionString = configuration["AzureStorage:ConnectionString"];
            _containerName = configuration["AzureStorage:TrainingImagesContainer"];
            _blobServiceClient = new BlobServiceClient(connectionString);
            _httpContextAccessor = httpContextAccessor;
            _scheduledTrainingService = scheduledTrainingService;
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
                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

                // Bắt đầu với truy vấn cơ bản
                var query = employeeFaceRepository.GetQueryable()
                    .Include(ef => ef.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                    .Where(ef => !ef.IsDeleted);

                // Lấy người dùng hiện tại
                var currentUserId = GetCurrentUserId();

                // Nếu không phải admin, chỉ lấy các face của employee thuộc công ty mà người dùng sở hữu
                if (!IsUserAdmin())
                {
                    query = query.Where(ef => ef.Employee.Company.Organization.UserID == currentUserId);
                }

                // Lọc theo employeeID nếu có
                if (employeeID.HasValue)
                {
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

        // Hàm helper để kiểm tra xem người dùng hiện tại có phải là admin hay không
        private bool IsUserAdmin()
        {
            try
            {
                var user = _httpContextAccessor.HttpContext?.User;
                if (user == null || !user.Identity.IsAuthenticated)
                {
                    _logger.LogWarning("User is null or not authenticated");
                    return false;
                }

                return user.IsInRole("ADMIN");
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Hàm helper để lấy ID của người dùng hiện tại
        private Guid GetCurrentUserId()
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("User ID not found in claims");
                throw new UnauthorizedAccessException("User ID not found");
            }

            return Guid.Parse(userId);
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

        public async Task<BaseResponse<EmployeeFacesStatusResponse>> GetEmployeeFacesStatusAsync(Guid employeeId)
        {
            try
            {
                var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
                var employee = await employeeRepository.GetQueryable()
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.IsDeleted)
                    return BaseResponse<EmployeeFacesStatusResponse>.ErrorResult("Employee not found or has been deleted!");

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var faces = await employeeFaceRepository.GetQueryable()
                    .Where(ef => ef.EmployeeID == employeeId && !ef.IsDeleted)
                    .OrderByDescending(ef => ef.CreatedDate)
                    .ToListAsync();

                if (!faces.Any())
                    return BaseResponse<EmployeeFacesStatusResponse>.SuccessResult(
                        new EmployeeFacesStatusResponse
                        {
                            EmployeeId = employeeId,
                            Faces = new List<EmployeeFaceResponse>(),
                            Status = EmployeeFacesStatus.WAITING_APPROVAL
                        },
                        "No face images found for this employee");

                var response = _mapper.Map<List<EmployeeFaceResponse>>(faces);
                var statusResponse = new EmployeeFacesStatusResponse
                {
                    EmployeeId = employeeId,
                    Faces = response,
                    Status = DetermineOverallStatus(faces)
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

        private EmployeeFacesStatus DetermineOverallStatus(List<EmployeeFace> faces)
        {
            if (faces.Any(f => f.Status == FaceStatus.WaitingApproval))
            {
                return EmployeeFacesStatus.WAITING_APPROVAL;
            }

            if (faces.All(f => f.Status == FaceStatus.PendingTraining ||
                               f.Status == FaceStatus.Active ||
                               f.Status == FaceStatus.Inactive))
            {
                return EmployeeFacesStatus.APPROVED;
            }

            if (faces.Any(f => f.Status == FaceStatus.Failed))
            {
                return EmployeeFacesStatus.FAILED;
            }

            return EmployeeFacesStatus.WAITING_APPROVAL;
        }

        public async Task<BaseResponse<List<EmployeeFaceResponse>>> ApproveOrDeclineEmployeeFacesAsync(
            Guid employeeId,
            FaceStatus status)
        {
            try
            {
                if (status != FaceStatus.Active && status != FaceStatus.Failed)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                        "Status must be either Active (approve) or Failed (decline)");
                }

                var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
                var employee = await employeeRepository.GetQueryable()
                    .Include(e => e.Company)
                    .FirstOrDefaultAsync(e => e.Id == employeeId);

                if (employee == null || employee.IsDeleted)
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("Employee not found or has been deleted!");
                }

                var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();
                var facesToUpdate = await employeeFaceRepository.GetQueryable()
                    .Where(ef => ef.EmployeeID == employeeId &&
                                ef.Status == FaceStatus.WaitingApproval &&
                                !ef.IsDeleted)
                    .ToListAsync();

                if (!facesToUpdate.Any())
                {
                    return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult("No faces waiting for approval found for this employee");
                }

                var updatedFaces = new List<EmployeeFaceResponse>();
                var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);

                foreach (var face in facesToUpdate)
                {
                    Uri currentUri = new Uri(face.FaceImageURL);
                    string blobName = currentUri.Segments.Last();

                    string currentBlobPath = currentUri.AbsolutePath.TrimStart('/');
                    currentBlobPath = currentBlobPath.Substring(currentBlobPath.IndexOf('/') + 1);

                    // Blob nguồn
                    var sourceBlob = containerClient.GetBlobClient(currentBlobPath);

                    if (status == FaceStatus.Active)
                    {
                        string newBlobPath = currentBlobPath.Replace("waiting-approval", "enroll");

                        var targetBlob = containerClient.GetBlobClient(newBlobPath);

                        // Copy blob
                        await targetBlob.StartCopyFromUriAsync(sourceBlob.Uri);

                        var copyOperation = await targetBlob.StartCopyFromUriAsync(sourceBlob.Uri);
                        BlobProperties properties = await targetBlob.GetPropertiesAsync();
                        while (properties.CopyStatus == CopyStatus.Pending)
                        {
                            await Task.Delay(500);
                            properties = await targetBlob.GetPropertiesAsync();
                        }

                        if (properties.CopyStatus == CopyStatus.Success)
                        {
                            await sourceBlob.DeleteAsync();

                            face.FaceImageURL = targetBlob.Uri.ToString();
                        }
                        else
                        {
                            _logger.LogError($"Failed to copy blob {currentBlobPath} to {newBlobPath}. Status: {properties.CopyStatus}");
                        }
                    }
                    // Trường hợp decline, không cần di chuyển ảnh, chỉ cập nhật trạng thái

                    // Cập nhật trạng thái của face
                    face.Status = status;
                    employeeFaceRepository.Update(face);

                    var response = _mapper.Map<EmployeeFaceResponse>(face);
                    updatedFaces.Add(response);
                }

                // Lưu thay đổi vào database
                await _unitOfWork.SaveChangesAsync();

                // Nếu ảnh được duyệt (status = Active), lên lịch train model sau 30 phút
                if (status == FaceStatus.Active && employee.CompanyID != Guid.Empty)
                {
                    try
                    {
                        // Trigger the employee faces approved event
                        var jobId = _scheduledTrainingService.ScheduleTraining(employee.CompanyID);
                        _logger.LogInformation($"Triggered employee faces approved event for company {employee.CompanyID}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to trigger training event after face approval for company {employee.CompanyID}");
                    }
                }

                string actionName = status == FaceStatus.Active ? "approved" : "declined";
                return BaseResponse<List<EmployeeFaceResponse>>.SuccessResult(
                    updatedFaces,
                    $"Successfully {actionName} {updatedFaces.Count} employee face(s)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error {(status == FaceStatus.Active ? "approving" : "declining")} employee faces");
                return BaseResponse<List<EmployeeFaceResponse>>.ErrorResult(
                    $"Error processing employee faces: {ex.Message}",
                    new List<string> { ex.ToString() });
            }
        }
    }
}