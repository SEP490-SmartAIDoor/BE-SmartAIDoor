using System.Text.Json;
using IntelligentDoorManagementSystem_API;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ModelController : ControllerBase
    {
        private static string ModelPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "ML/MLModel.mlnet"
        );
        private static string MetadataPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "ML/model_metadata.json"
        );
        private readonly MLContext _mlContext;

        public ModelController()
        {
            _mlContext = new MLContext();
        }

        [HttpPost("retrain")]
        public async Task<IActionResult> RetrainModel()
        {
            try
            {
                // Load training data
                var data = MLModel.LoadImageFromFolder(_mlContext, "ML/Data");

                // Retrain the model
                var trainedModel = MLModel.RetrainModel(_mlContext, data);
                _mlContext.Model.Save(trainedModel, data.Schema, ModelPath);

                // Save metadata
                var metadata = new
                {
                    ModelName = "ADSFOModels-V1",
                    Version = "1",
                    TrainedDate = DateTime.UtcNow,
                };
                await System.IO.File.WriteAllTextAsync(
                    MetadataPath,
                    System.Text.Json.JsonSerializer.Serialize(metadata)
                );

                return Ok(
                    BaseResponse<object>.SuccessResult(
                        null,
                        "Model retrained and saved successfully."
                    )
                );
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    BaseResponse<object>.ErrorResult($"Error retraining model: {ex.Message}")
                );
            }
        }

        [HttpGet("download")]
        public IActionResult DownloadModel()
        {
            if (!System.IO.File.Exists(ModelPath))
                return NotFound(BaseResponse<object>.ErrorResult("Model file not found."));

            var fileBytes = System.IO.File.ReadAllBytes(ModelPath);
            return File(fileBytes, "application/octet-stream", "ADSFOModels-V1.mlnet");
        }

        [HttpGet]
        public IActionResult GetModelInfo()
        {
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
