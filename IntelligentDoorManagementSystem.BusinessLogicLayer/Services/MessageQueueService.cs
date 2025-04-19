using System;
using System.Text;
using System.Text.Json;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace BusinessLogicLayer.Services
{
    public class MessageQueueService : IMessageQueueService, IDisposable
    {
        private readonly IConnection _connection;
        private readonly ConnectionFactory _factory;
        private readonly string _trainingQueue;
        private readonly string _clientNotifyQueue;

        public MessageQueueService(IConfiguration config)
        {
            _trainingQueue = config["RabbitMQ:TrainQueue"];
            _clientNotifyQueue = config["RabbitMQ:ClientNotifyQueue"];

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

            _connection = _factory.CreateConnection();
        }

        public void SendTrainingRequest(object message)
            => SendMessage(_trainingQueue, message);

        public void SendClientNotify(object message)
            => SendMessage(_clientNotifyQueue, message);

        private void SendMessage(string queue, object message)
        {
            using var channel = _connection.CreateModel();
            channel.QueueDeclare(
                queue: queue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var props = channel.CreateBasicProperties();
            props.Persistent = true;

            channel.BasicPublish(
                exchange: "",
                routingKey: queue,
                basicProperties: props,
                body: body);
        }

        public void Dispose()
        {
            try { _connection?.Close(); } catch { }
        }
    }
}
