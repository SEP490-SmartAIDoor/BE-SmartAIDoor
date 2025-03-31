using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace BusinessLogicLayer.Models.Responses.CompanyResponse
{
    public class CompanyResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public Guid OrganizationID { get; set; }
        public OrganizationResponse Organization { get; set; }
        public Guid CompanyTypeID { get; set; }
        public string CompanyName { get; set; }
        public LocationResponse.LocationResponse Location { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime LastUpdatedDate { get; set; }
        public string LastUpdatedBy { get; set; }
        public List<OrderResponse.OrderResponse> Orders { get; set; } = new List<OrderResponse.OrderResponse>();
    }
}
