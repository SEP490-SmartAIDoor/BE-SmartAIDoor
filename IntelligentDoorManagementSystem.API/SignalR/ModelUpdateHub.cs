using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntelligentDoorManagementSystem.API.Hubs
{
    /// <summary>
    /// SignalR hub for model deployment notifications to edge devices
    /// </summary>
    public class ModelUpdateHub : Hub
    {
        private readonly ILogger<ModelUpdateHub> _logger;
        private static readonly Dictionary<string, string> _deviceConnections = new Dictionary<string, string>();
        private static readonly Dictionary<string, List<string>> _companyDevices = new Dictionary<string, List<string>>();

        public ModelUpdateHub(ILogger<ModelUpdateHub> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Registers a device with the hub for company-specific notifications
        /// </summary>
        public async Task RegisterDevice(string deviceId, string companyId)
        {
            try
            {
                var connectionId = Context.ConnectionId;
                _logger.LogInformation($"Device {deviceId} for company {companyId} registered with connection ID {connectionId}");

                // Store the connection mapping
                _deviceConnections[deviceId] = connectionId;

                // Add device to company list
                if (!_companyDevices.ContainsKey(companyId))
                {
                    _companyDevices[companyId] = new List<string>();
                }
                if (!_companyDevices[companyId].Contains(deviceId))
                {
                    _companyDevices[companyId].Add(deviceId);
                }

                // Add to group based on company ID
                await Groups.AddToGroupAsync(connectionId, companyId);
                await Clients.Caller.SendAsync("DeviceRegistered", $"Device {deviceId} registered successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error registering device {deviceId} for company {companyId}");
                await Clients.Caller.SendAsync("Error", $"Registration failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Reports the status of a model deployment back to the server
        /// </summary>
        public async Task ReportDeploymentStatus(string deviceId, string companyId, string modelId, bool success, string message)
        {
            try
            {
                _logger.LogInformation($"Deployment status from device {deviceId}, company {companyId}, model {modelId}: {(success ? "Success" : "Failed")} - {message}");

                // Ghi log trạng thái triển khai ở server
                // TODO: Lưu trạng thái triển khai vào database nếu cần

                // Thông báo cho admin về trạng thái triển khai
                await Clients.Group("Admins").SendAsync("DeploymentStatusReport", deviceId, companyId, modelId, success, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing deployment status report from device {deviceId}");
            }
        }

        /// <summary>
        /// Send model deployment notification to all devices in a company
        /// </summary>
        public async Task ModelDeployment(string companyId, string modelId)
        {
            try
            {
                _logger.LogInformation($"Broadcasting model deployment notification to company {companyId} for model {modelId}");

                // Broadcast to company group
                await Clients.Group(companyId).SendAsync("ModelDeployment", companyId, modelId);

                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending model deployment notification to company {companyId}");
                throw;
            }
        }

        /// <summary>
        /// Called when a connection is closed
        /// </summary>
        public override Task OnDisconnectedAsync(Exception exception)
        {
            // Find and remove the disconnected device
            string disconnectedDeviceId = null;
            foreach (var device in _deviceConnections)
            {
                if (device.Value == Context.ConnectionId)
                {
                    disconnectedDeviceId = device.Key;
                    break;
                }
            }

            if (disconnectedDeviceId != null)
            {
                _logger.LogInformation($"Device {disconnectedDeviceId} disconnected");
                _deviceConnections.Remove(disconnectedDeviceId);

                // Remove from company devices list
                foreach (var company in _companyDevices)
                {
                    if (company.Value.Contains(disconnectedDeviceId))
                    {
                        company.Value.Remove(disconnectedDeviceId);
                        _logger.LogInformation($"Removed device {disconnectedDeviceId} from company {company.Key} device list");
                    }
                }
            }

            return base.OnDisconnectedAsync(exception);
        }
    }
}