using BusinessLogicLayer.ServiceContracts;
using Hangfire;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    /// <summary>
    /// Service cho lên lịch và thực thi training model AI
    /// </summary>
    public class ScheduledTrainingService : IScheduledTrainingService
    {
        private readonly ILogger<ScheduledTrainingService> _logger;
        private readonly ICompanyAIService _companyAIService;
        private static readonly Dictionary<Guid, string> _pendingTrainingJobs = new Dictionary<Guid, string>();

        public ScheduledTrainingService(
            ILogger<ScheduledTrainingService> logger,
            ICompanyAIService companyAIService)
        {
            _logger = logger;
            _companyAIService = companyAIService;
        }

        /// <summary>
        /// Lên lịch training AI model cho một công ty cụ thể để chạy sau 30 phút
        /// </summary>
        /// <param name="companyId">ID của công ty cần train model</param>
        /// <param name="modelVersion">Phiên bản model (tùy chọn)</param>
        /// <returns>ID của job đã lên lịch</returns>
        public string ScheduleTraining(Guid companyId, string modelVersion = "1.0")
        {
            try
            {
                // Kiểm tra xem đã có job nào đang chờ cho company này chưa
                lock (_pendingTrainingJobs)
                {
                    if (_pendingTrainingJobs.TryGetValue(companyId, out string existingJobId))
                    {
                        _logger.LogInformation($"Đã tìm thấy job training hiện có (ID: {existingJobId}) cho công ty {companyId}. Sử dụng job đã có.");
                        return existingJobId;
                    }

                    _logger.LogInformation($"Lên lịch job training mới cho công ty {companyId} để chạy sau 60 phút");

                    // Lên lịch job sử dụng Hangfire
                    var jobId = BackgroundJob.Schedule(
                        () => ExecuteScheduledTrainingAsync(companyId, modelVersion),
                        TimeSpan.FromSeconds(5) // Reduce to 5 seconds for demonstration purposes
                    );

                    // Lưu thông tin job vào dictionary
                    _pendingTrainingJobs[companyId] = jobId;

                    _logger.LogInformation($"Job training đã được lên lịch thành công với ID: {jobId} cho công ty {companyId}");
                    return jobId;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi lên lịch job training cho công ty {companyId}");
                throw;
            }
        }

        /// <summary>
        /// Thực thi job training AI model đã lên lịch
        /// </summary>
        /// <param name="companyId">ID của công ty</param>
        /// <param name="modelVersion">Phiên bản model</param>
        /// <returns>Task đại diện cho thao tác bất đồng bộ</returns>
        [AutomaticRetry(Attempts = 0)] // Tắt tự động thử lại
        public async Task<bool> ExecuteScheduledTrainingAsync(Guid companyId, string modelVersion)
        {
            try
            {
                _logger.LogInformation($"Đang thực thi job training đã lên lịch cho công ty {companyId}");

                // Xóa job khỏi danh sách pending job
                lock (_pendingTrainingJobs)
                {
                    _pendingTrainingJobs.Remove(companyId);
                }

                // Bắt đầu quá trình training - bỏ qua xác thực người dùng vì chạy ở background
                var result = await _companyAIService.StartTrainingAsync(companyId, modelVersion, skipUserValidation: true);

                if (result.Success)
                {
                    _logger.LogInformation($"Training đã bắt đầu thành công cho công ty {companyId}, ID model: {result.CompanyModelId}");
                    return true;
                }
                else
                {
                    _logger.LogWarning($"Không thể bắt đầu training cho công ty {companyId}: {result.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi thực thi job training đã lên lịch cho công ty {companyId}");
                return false;
            }
        }
    }
}