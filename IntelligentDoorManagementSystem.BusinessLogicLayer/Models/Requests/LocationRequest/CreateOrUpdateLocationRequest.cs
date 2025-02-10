using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.LocationRequest
{
    public class CreateOrUpdateLocationRequest : BaseRequest
    {
        [JsonIgnore]
        public Guid CompanyID { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string District { get; set; }
    }
}
