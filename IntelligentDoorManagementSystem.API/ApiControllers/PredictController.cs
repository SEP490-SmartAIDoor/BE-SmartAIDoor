using IntelligentDoorManagementSystem_API;
using IntelligentDoorManagementSystem.API.ML;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ML;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PredictController : ControllerBase
    {
        private const float ConfidenceThreshold = 0.7f;

        [HttpPost]
        public async Task<IActionResult> Predict(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(BaseResponse<string>.ErrorResult("No file uploaded."));
            }

            try
            {
                byte[] imageBytes;
                using (var memoryStream = new MemoryStream())
                {
                    await file.CopyToAsync(memoryStream);
                    imageBytes = memoryStream.ToArray();
                }

                var input = new MLModel.ModelInput { ImageSource = imageBytes };

                var result = MLModel.Predict(input);

                // Determine the highest confidence score
                var maxScore = result.Score.Max();
                if (maxScore < ConfidenceThreshold)
                {
                    return Ok(
                        BaseResponse<object>.SuccessResult(
                            null,
                            $"Prediction confidence is too low. Maximum confidence score: {maxScore:F2}."
                        )
                    );
                }

                var response = new
                {
                    PredictedLabel = result.PredictedLabel,
                    Score = result.Score,
                    Confidence = maxScore,
                };

                return Ok(BaseResponse<object>.SuccessResult(response, "Prediction successful."));
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    BaseResponse<string>.ErrorResult($"Internal Server Error: {ex.Message}")
                );
            }
        }
    }
}
