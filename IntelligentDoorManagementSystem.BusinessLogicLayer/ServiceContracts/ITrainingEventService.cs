using BusinessLogicLayer.Events;
using System;

namespace BusinessLogicLayer.ServiceContracts
{
    /// <summary>
    /// Interface cho dịch vụ sự kiện training
    /// </summary>
    public interface ITrainingEventService
    {
        /// <summary>
        /// Event được kích hoạt khi training bắt đầu
        /// </summary>
        event EventHandler<TrainingStartedEventArgs> TrainingStarted;

        /// <summary>
        /// Event được kích hoạt khi training hoàn thành
        /// </summary>
        event EventHandler<TrainingCompletedEventArgs> TrainingCompleted;

        /// <summary>
        /// Event được kích hoạt khi model được triển khai
        /// </summary>
        event EventHandler<ModelDeployedEventArgs> ModelDeployed;

        /// <summary>
        /// Phát ra sự kiện training bắt đầu
        /// </summary>
        void RaiseTrainingStarted(Guid companyId, string modelVersion, Guid? modelId);

        /// <summary>
        /// Phát ra sự kiện training hoàn thành
        /// </summary>
        void RaiseTrainingCompleted(Guid companyId, Guid modelId);

        /// <summary>
        /// Phát ra sự kiện model được triển khai
        /// </summary>
        void RaiseModelDeployed(Guid companyId, Guid modelId);
    }
}