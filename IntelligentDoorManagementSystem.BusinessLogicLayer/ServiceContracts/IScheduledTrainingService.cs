using System;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    /// <summary>
    /// Interface for scheduling and executing AI model training
    /// </summary>
    public interface IScheduledTrainingService
    {
        /// <summary>
        /// Schedules an AI model training job for a specific company to run after 30 minutes
        /// </summary>
        /// <param name="companyId">The ID of the company for which to train the model</param>
        /// <param name="modelVersion">Optional model version parameter</param>
        /// <returns>The ID of the scheduled job</returns>
        string ScheduleTraining(Guid companyId, string modelVersion = "1.0");

        /// <summary>
        /// Executes a scheduled AI model training job
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <param name="modelVersion">The model version to train</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        Task<bool> ExecuteScheduledTrainingAsync(Guid companyId, string modelVersion);
    }
}