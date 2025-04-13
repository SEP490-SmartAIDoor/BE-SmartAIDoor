using BusinessLogicLayer.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Training
{
    public class TrainingResultMessage
    {
        public Guid CompanyId { get; set; }
        public TrainingResultContent Result { get; set; }
    }

    public class TrainingResultContent
    {
        public string? ModelId { get; set; }
        public string? ModelVersion { get; set; }
        public string? ModelPath { get; set; }
        public Dictionary<string, object>? Metrics { get; set; }
        public string? Error { get; set; }
    }
}
