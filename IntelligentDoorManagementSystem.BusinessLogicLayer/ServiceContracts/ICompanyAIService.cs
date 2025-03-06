using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface ICompanyAIService
    {
        /// <summary>
        /// Starts the AI training process for a company
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <param name="userId">The ID of the user initiating the training</param>
        /// <returns>Success status, message, and model ID if created</returns>
        Task<(bool Success, string Message, Guid? CompanyModelId)> StartTrainingAsync(Guid companyId, Guid userId);

        /// <summary>
        /// Updates the progress of an ongoing training
        /// </summary>
        /// <param name="companyId">The ID of the company as string</param>
        /// <param name="progress">The progress percentage (0-100)</param>
        /// <returns>Success status</returns>
        Task<bool> UpdateTrainingProgressAsync(string companyId, int progress);

        /// <summary>
        /// Completes the training process and updates model data
        /// </summary>
        /// <param name="companyId">The ID of the company as string</param>
        /// <param name="trainingResult">JSON string containing training results</param>
        /// <returns>Success status</returns>
        Task<bool> CompleteTrainingAsync(string companyId, string trainingResult);

        /// <summary>
        /// Handles errors that occur during training
        /// </summary>
        /// <param name="companyId">The ID of the company as string</param>
        /// <param name="errorMessage">The error message</param>
        /// <returns>Success status</returns>
        Task<bool> HandleTrainingErrorAsync(string companyId, string errorMessage);

        /// <summary>
        /// Gets all AI models for a company
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <param name="userId">The ID of the requesting user</param>
        /// <returns>Success status, model data, and message</returns>
        Task<(bool Success, object Data, string Message)> GetCompanyModelsAsync(Guid companyId, Guid userId);

        /// <summary>
        /// Gets the current training status for a company
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <param name="userId">The ID of the requesting user</param>
        /// <returns>Success status, status data, and message</returns>
        Task<(bool Success, object Data, string Message)> GetTrainingStatusAsync(Guid companyId, Guid userId);
    }
}