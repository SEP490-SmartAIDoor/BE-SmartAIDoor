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
        /// <param name="modelVersion">The version of the model to be created</param>
        /// <returns>Success status, message, and model ID if created</returns>
        Task<(bool Success, string Message, Guid? CompanyModelId)> StartTrainingAsync(Guid companyId, string modelVersion = "1.0", bool skipUserValidation = false);

        /// <summary>
        /// Updates the progress of an ongoing training
        /// </summary>
        /// <param name="companyId">The ID of the company as string</param>
        /// <param name="progress">The progress percentage (0-100)</param>
        /// <returns>Success status</returns>
        Task<bool> UpdateTrainingProgressAsync(Guid companyId, int progress);

        /// <summary>
        /// Completes the training process and updates model data
        /// </summary>
        /// <param name="companyId">The ID of the company as string</param>
        /// <param name="trainingResult">JSON string containing training results</param>
        /// <returns>Success status</returns>
        Task<bool> CompleteTrainingAsync(Guid companyId, string trainingResult);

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
        /// <returns>Success status, model data, and message</returns>
        Task<(bool Success, object Data, string Message)> GetCompanyModelsAsync(Guid companyId);

        /// <summary>
        /// Gets the current training status for a company
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <returns>Success status, status data, and message</returns>
        Task<(bool Success, object Data, string Message)> GetTrainingStatusAsync(Guid companyId);

        /// <summary>
        /// Deploys a model to edge devices
        /// </summary>
        /// <param name="companyId">The ID of the company</param>
        /// <param name="modelId">The ID of the model to deploy</param>
        /// <returns>Success status, message</returns>
        Task<(bool Success, string Message)> DeployModelAsync(Guid companyId, Guid modelId, bool skipUserValidation = false);

        /// <summary>
        /// Gets the model file for downloading
        /// </summary>
        /// <param name="modelId">The ID of the model</param>
        /// <returns>Success status, file data, file name, and message</returns>
        Task<(bool Success, byte[] FileData, string FileName, string Message)> GetModelFileAsync(Guid modelId);

        /// <summary>
        /// Gets information about a model
        /// </summary>
        /// <param name="modelId">The ID of the model</param>
        /// <returns>Success status, model info data, and message</returns>
        Task<(bool Success, object Data, string Message)> GetModelInfoAsync(Guid modelId);
        Task<(bool Success, string Message, Guid? CompanyModelId)> RetryTrainingAsync(Guid companyId, string modelVersion = "1.0");
        Task<(bool Success, string Message)> UpdateModelInfoAsync(Guid modelId, string modelName, string version);
    }
}