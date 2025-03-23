using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.LocationRequest;

namespace BusinessLogicLayer.Models.Requests.CompanyRequest
{
    public class CreateOrUpdateCompanyRequest : BaseRequest
    {
        public string CompanyName { get; set; }
        public Guid OrganizationID { get; set; }
        public Guid CompanyTypeID { get; set; }
        public CreateOrUpdateLocationRequest Location { get; set; }
        public int EmployeeCount { get; set; }
    }
}
