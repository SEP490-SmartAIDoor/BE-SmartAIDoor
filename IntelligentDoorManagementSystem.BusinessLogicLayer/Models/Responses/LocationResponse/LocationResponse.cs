using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

namespace BusinessLogicLayer.Models.Responses.LocationResponse
{
    public class LocationResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public Guid CompanyID { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string District { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime LastUpdatedDate { get; set; }
        public string LastUpdatedBy { get; set; }
        public ICollection<TimeSlotLocationResponse> TimeSlots { get; set; }
    }
}
