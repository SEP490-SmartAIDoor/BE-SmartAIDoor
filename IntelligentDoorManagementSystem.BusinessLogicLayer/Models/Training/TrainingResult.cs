using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Training
{
    public class TrainingResult
    {
        [JsonPropertyName("modelId")]
        public string ModelId { get; set; }

        [JsonPropertyName("modelVersion")]
        public string ModelVersion { get; set; }

        [JsonPropertyName("modelPath")]
        public string ModelPath { get; set; }

        [JsonPropertyName("metrics")]
        public Dictionary<string, object> Metrics { get; set; }

        [JsonPropertyName("totalFacesCount")]
        public int TotalFacesCount { get; set; }

        [JsonPropertyName("totalEmployeesCount")]
        public int TotalEmployeesCount { get; set; }

        [JsonPropertyName("faceResults")]
        public List<FaceResult> FaceResults { get; set; }

        [JsonPropertyName("partiallyFailed")]
        public bool PartiallyFailed { get; set; }

        [JsonPropertyName("failedEmployees")]
        public List<string> FailedEmployees { get; set; }
    }

    public class FaceResult
    {
        [JsonPropertyName("faceId")]
        public string FaceId { get; set; }

        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }
    }
}
