using BusinessLogicLayer.Models.Requests.EmployeeFaceRequest;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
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
    }
}
