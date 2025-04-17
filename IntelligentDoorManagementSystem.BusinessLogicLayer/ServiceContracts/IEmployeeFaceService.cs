using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IEmployeeFaceService
    {
        Task<BaseResponse<List<EmployeeFaceResponse>>> UploadEmployeeFacesAsync(Guid employeeId, EmployeeFaceUploadRequest request);
        Task<BaseResponse<List<EmployeeFaceResponse>>> GetEmployeeFacesAsync(Guid employeeId);
        Task<BaseResponse<EmployeeFaceResponse>> UpdateFaceStatusAsync(Guid faceId, FaceStatus newStatus);
        Task<BaseResponse<EmployeeFacesStatusResponse>> GetEmployeeFacesStatusAsync(Guid employeeId);
        Task<BaseListResponse<EmployeeFaceResponse>> GetAllEmployeeFacesPagingAsync(
            int pageNumber,
            int pageSize,
            string sortColumn,
            bool sortDescending,
            FaceStatus? status = null,
            DateTime? validFrom = null,
            DateTime? validTo = null,
            Guid? employeeID = null);
        Task<BaseResponse<List<EmployeeFaceResponse>>> ApproveOrDeclineEmployeeFacesAsync(Guid employeeId, FaceStatus status, string? declineReason = null);
        Task InvalidateExpiredFacesAsync();
    }
}
