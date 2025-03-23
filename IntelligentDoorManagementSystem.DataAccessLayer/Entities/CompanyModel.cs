using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccessLayer.Entities
{
    public class CompanyModel : BaseEntity
    {
        public Guid CompanyID { get; set; }
        public string? ModelName { get; set; }
        public string? Version { get; set; }
        public string ModelPath { get; set; }
        public ModelStatus Status { get; set; }
        public DateTime TrainedDate { get; set; }
        public string? TrainingMetrics { get; set; }
        public int? TotalFacesCount { get; set; }
        public int? TotalEmployeesCount { get; set; }
        public virtual Company Company { get; set; }
    }
}
