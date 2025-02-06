using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests
{
    public class BaseRequest
    {
        [JsonIgnore]
        public Guid? Id { get; set; }

        [JsonIgnore]
        public string? Code { get; set; }
        
        [JsonIgnore]
        public string? CreatedBy { get; set; }

        [JsonIgnore]
        public DateTime? CreatedDate { get; set; }

        [JsonIgnore]
        public DateTime? StartDate { get; set; }

        [JsonIgnore]
        public DateTime? EndDate { get; set; }

        [JsonIgnore]
        public string? LastUpdatedBy { get; set; }

        [JsonIgnore]
        public DateTime? LastUpdatedDate { get; set; }

        [JsonIgnore]
        public bool? IsDeleted { get; set; }
    }
}
