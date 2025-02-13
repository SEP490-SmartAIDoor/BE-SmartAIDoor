using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using IntelligentDoorManagementSystem_MLService;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ModelController : ControllerBase
    {
        private static readonly string MlServiceBasePath = Path.GetFullPath(
            Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "..",
                "..",
                "..",
                "../IntelligentDoorManagementSystem.MLService"
            )
        );

        private static readonly string DataPath = Path.Combine(MlServiceBasePath, "ML", "Data");
        private static readonly string TempDataPath = Path.Combine(MlServiceBasePath, "ML", "TempData");
        private static readonly string ModelPath = Path.Combine(MlServiceBasePath, "MLModel.mlnet");
        private static readonly string MetadataPath = Path.Combine(MlServiceBasePath, "ML", "model_metadata.json");

        private readonly MLContext _mlContext;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ModelController> _logger;

        public ModelController(IConfiguration configuration, ILogger<ModelController> logger)
        {
            _mlContext = new MLContext();
            _configuration = configuration;
            _logger = logger;
            _blobServiceClient = new BlobServiceClient(_configuration["AzureStorage:ConnectionString"]);

            var mlnetPath = Environment.GetEnvironmentVariable("MICROSOFTML_RESOURCE_PATH");
            if (string.IsNullOrEmpty(mlnetPath))
            {
                mlnetPath = "/tmp/MLNET";
                Environment.SetEnvironmentVariable("MICROSOFTML_RESOURCE_PATH", mlnetPath);
                _logger.LogInformation($"Set MICROSOFTML_RESOURCE_PATH to {mlnetPath}");
            }
        }

        private bool EnsureDirectoriesExist()
        {
            try
            {
                var directories = new[]
                {
                    MlServiceBasePath,
                    Path.Combine(MlServiceBasePath, "ML"),
                    DataPath,
                    TempDataPath,
                    Path.GetDirectoryName(ModelPath),
                    Path.GetDirectoryName(MetadataPath),
                    Environment.GetEnvironmentVariable("MICROSOFTML_RESOURCE_PATH")
                };

                foreach (var dir in directories.Where(d => !string.IsNullOrEmpty(d)))
                {
                    if (!Directory.Exists(dir))
                    {
                        _logger.LogInformation($"Creating directory: {dir}");
                        Directory.CreateDirectory(dir);
                    }

                    try
                    {
                        var testFile = Path.Combine(dir, ".writeTest");
                        System.IO.File.WriteAllText(testFile, "test");
                        System.IO.File.Delete(testFile);
                        _logger.LogInformation($"Verified write permissions for directory: {dir}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Directory {dir} is not writable: {ex.Message}");
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error ensuring directories exist: {ex.Message}");
                return false;
            }
        }

        private async Task DownloadTrainingImagesFromBlob()
        {
            try
            {
                // Ensure temp directory exists
                if (!Directory.Exists(TempDataPath))
                {
                    Directory.CreateDirectory(TempDataPath);
                }

                // Get container client
                var containerClient = _blobServiceClient.GetBlobContainerClient(
                    _configuration["AzureStorage:TrainingImagesContainer"]
                );

                await foreach (BlobHierarchyItem blobItem in containerClient.GetBlobsByHierarchyAsync(delimiter: "/"))
                {
                    if (blobItem.IsPrefix)
                    {
                        string labelDir = Path.Combine(TempDataPath, blobItem.Prefix.TrimEnd('/'));
                        Directory.CreateDirectory(labelDir);

                        // List blobs in this prefix (directory)
                        var prefixClient = containerClient.GetBlobsByHierarchyAsync(prefix: blobItem.Prefix);
                        await foreach (var blob in prefixClient)
                        {
                            if (!blob.IsPrefix)
                            {
                                // Download each image
                                var blobClient = containerClient.GetBlobClient(blob.Blob.Name);
                                string localPath = Path.Combine(TempDataPath, blob.Blob.Name);
                                await blobClient.DownloadToAsync(localPath);
                                _logger.LogInformation($"Downloaded: {blob.Blob.Name}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error downloading training images: {ex.Message}");
                throw;
            }
        }

        private void CleanupTempDirectory()
        {
            try
            {
                if (Directory.Exists(TempDataPath))
                {
                    Directory.Delete(TempDataPath, true);
                    _logger.LogInformation("Cleaned up temporary directory");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error cleaning up temp directory: {ex.Message}");
            }
        }

        [HttpPost("retrain")]
        public async Task<IActionResult> RetrainModel()
        {
            try
            {
                _logger.LogInformation("Starting model retraining process...");

                // Ensure all required directories exist and are writable
                if (!EnsureDirectoriesExist())
                {
                    return StatusCode(500, BaseResponse<object>.ErrorResult(
                        "Failed to create or verify required directories. Check permissions and paths."
                    ));
                }

                // Download images from blob storage to temp directory
                _logger.LogInformation("Downloading training images...");
                await DownloadTrainingImagesFromBlob();

                // Verify that TempDataPath exists and has files
                if (!Directory.Exists(TempDataPath) || !Directory.GetFiles(TempDataPath, "*.*", SearchOption.AllDirectories).Any())
                {
                    return StatusCode(500, BaseResponse<object>.ErrorResult(
                        "No training data found in temporary directory."
                    ));
                }

                _logger.LogInformation("Loading training data...");
                var data = MLModel.LoadImageFromFolder(_mlContext, TempDataPath);

                _logger.LogInformation("Training model...");
                var trainedModel = MLModel.RetrainModel(_mlContext, data);

                _logger.LogInformation("Saving trained model...");
                _mlContext.Model.Save(trainedModel, data.Schema, ModelPath);

                var metadata = new
                {
                    ModelName = "ADSFOModels-V1",
                    Version = Guid.NewGuid().ToString(),
                    TrainedDate = DateTime.UtcNow,
                };

                await System.IO.File.WriteAllTextAsync(
                    MetadataPath,
                    JsonSerializer.Serialize(metadata)
                );

                _logger.LogInformation("Model training completed successfully");

                CleanupTempDirectory();

                return Ok(BaseResponse<object>.SuccessResult(
                    metadata,
                    "Model retrained and saved successfully."
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retraining model: {ex.Message}");
                CleanupTempDirectory();
                return StatusCode(500, BaseResponse<object>.ErrorResult(
                    $"Error retraining model: {ex.Message}"
                ));
            }
        }

        [HttpGet("download")]
        public IActionResult DownloadModel()
        {
            if (!System.IO.File.Exists(ModelPath))
                return NotFound(BaseResponse<object>.ErrorResult("Model file not found."));

            var fileBytes = System.IO.File.ReadAllBytes(ModelPath);
            return base.File(fileBytes, "application/octet-stream", "ADSFOModels-V1.mlnet");
        }

        [HttpGet]
        public IActionResult GetModelInfo()
        {
            // Ensure directories exist before accessing metadata
            if (!EnsureDirectoriesExist())
            {
                return StatusCode(500, BaseResponse<object>.ErrorResult(
                    "Failed to create or verify required directories. Check permissions and paths."
                ));
            }

            if (!System.IO.File.Exists(MetadataPath))
            {
                var defaultMetadata = new
                {
                    ModelName = "ADSFOModels-V1",
                    Version = "1",
                    TrainedDate = DateTime.UtcNow,
                };
                System.IO.File.WriteAllText(
                    MetadataPath,
                    JsonSerializer.Serialize(defaultMetadata)
                );
            }

            var metadataJson = System.IO.File.ReadAllText(MetadataPath);
            return Ok(
                BaseResponse<object>.SuccessResult(JsonSerializer.Deserialize<object>(metadataJson))
            );
        }
    }
}