using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BusinessLogicLayer.Models.Training
{
    public class TrainingResultMessage
    {
        [JsonPropertyName("companyId")]
        public Guid CompanyId { get; set; }

        [JsonPropertyName("result")]
        public TrainingResultContent Result { get; set; }
    }

    public class TrainingResultContent
    {
        [JsonPropertyName("modelId")]
        public string? ModelId { get; set; }

        [JsonPropertyName("modelVersion")]
        public string? ModelVersion { get; set; }

        [JsonPropertyName("modelPath")]
        public string? ModelPath { get; set; }

        [JsonPropertyName("metrics")]
        public Dictionary<string, object>? Metrics { get; set; }

        [JsonPropertyName("totalFacesCount")]
        public int TotalFacesCount { get; set; }

        [JsonPropertyName("totalEmployeesCount")]
        public int TotalEmployeesCount { get; set; }

        [JsonPropertyName("faceResults")]
        public List<object>? FaceResults { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("errorDetails")]
        public ErrorDetails? ErrorDetails { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("partiallyFailed")]
        public bool PartiallyFailed { get; set; }

        [JsonPropertyName("failedEmployees")]
        public List<string>? FailedEmployees { get; set; }
    }

    public class ErrorDetails
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("timestamp")]
        public double Timestamp { get; set; }

        [JsonPropertyName("error_type")]
        public string? ErrorType { get; set; }

        [JsonPropertyName("failed_employees")]
        public List<string>? FailedEmployees { get; set; }
    }
}