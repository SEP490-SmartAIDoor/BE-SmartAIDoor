using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    public class RabbitMQConnectionService : IRabbitMQConnectionService, IDisposable
    {
        private readonly ILogger<RabbitMQConnectionService> _logger;
        private readonly IConnection _connection;
        private readonly ConnectionFactory _factory;
        private bool _disposed = false;

        public RabbitMQConnectionService(IConfiguration config, ILogger<RabbitMQConnectionService> logger)
        {
            _logger = logger;

            _factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:Hostname"],
                Port = int.Parse(config["RabbitMQ:Port"]),
                UserName = config["RabbitMQ:Username"],
                Password = config["RabbitMQ:Password"],
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                RequestedHeartbeat = TimeSpan.FromSeconds(10)
            };

            try
            {
                _logger.LogInformation($"Establishing RabbitMQ connection to {_factory.HostName}:{_factory.Port} as {_factory.UserName}");
                _connection = _factory.CreateConnection();
                _logger.LogInformation("RabbitMQ connection established successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to establish RabbitMQ connection on service startup");
                throw;
            }
        }

        public IConnection GetConnection()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMQConnectionService));

            return _connection;
        }

        public IModel CreateChannel()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMQConnectionService));

            return _connection.CreateModel();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                if (_connection != null && _connection.IsOpen)
                {
                    _connection.Close();
                    _logger.LogInformation("RabbitMQ connection closed");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while closing RabbitMQ connection");
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
