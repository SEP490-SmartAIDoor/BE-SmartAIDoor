using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.CompanyModelResponse
{
    public class CompanyModelResponse
    {
        public Guid Id { get; set; }
        public Guid CompanyID { get; set; }
        public string ModelName { get; set; }
        public string Version { get; set; }
        public string ModelPath { get; set; }
        public string Status { get; set; }
        public DateTime TrainedDate { get; set; }
        public string TrainingMetrics { get; set; }
        public int? TotalFacesCount { get; set; }
        public int? TotalEmployeesCount { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
