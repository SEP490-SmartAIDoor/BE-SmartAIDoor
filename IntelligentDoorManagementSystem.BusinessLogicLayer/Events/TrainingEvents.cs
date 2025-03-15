using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Events
{
    /// <summary>
    /// Event data cho training bắt đầu
    /// </summary>
    public class TrainingStartedEventArgs : EventArgs
    {
        public Guid CompanyId { get; set; }
        public string ModelVersion { get; set; }
        public Guid? ModelId { get; set; }

        public TrainingStartedEventArgs(Guid companyId, string modelVersion, Guid? modelId)
        {
            CompanyId = companyId;
            ModelVersion = modelVersion;
            ModelId = modelId;
        }
    }

    /// <summary>
    /// Event data cho training hoàn thành
    /// </summary>
    public class TrainingCompletedEventArgs : EventArgs
    {
        public Guid CompanyId { get; set; }
        public Guid ModelId { get; set; }

        public TrainingCompletedEventArgs(Guid companyId, Guid modelId)
        {
            CompanyId = companyId;
            ModelId = modelId;
        }
    }

    /// <summary>
    /// Event data cho model deployment
    /// </summary>
    public class ModelDeployedEventArgs : EventArgs
    {
        public Guid CompanyId { get; set; }
        public Guid ModelId { get; set; }

        public ModelDeployedEventArgs(Guid companyId, Guid modelId)
        {
            CompanyId = companyId;
            ModelId = modelId;
        }
    }
}
