using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BusinessLogicLayer.Models.Requests.EmployeeRequest;

public class EmployeeImportRequest
{
    [Required]
    public Guid CompanyId { get; set; }

    [Required] public IFormFile ExcelFile { get; set; }
}