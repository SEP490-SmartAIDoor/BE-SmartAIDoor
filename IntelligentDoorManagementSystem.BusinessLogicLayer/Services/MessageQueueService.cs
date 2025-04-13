using BusinessLogicLayer.ServiceContracts;
using IntelligentDoorManagementSystem.API;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Services
{
    public class MessageQueueService : IMessageQueueService
    {
        private readonly RabbitMQSettings _settings;
        private readonly IConnection _connection;

        public MessageQueueService(IOptions<RabbitMQSettings> options)
        {
            _settings = options.Value;

            var factory = new ConnectionFactory()
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password
            };

            _connection = factory.CreateConnection();
        }

        public void SendTrainingRequest(object message)
        {
            SendMessage(_settings.TrainQueue, message);
        }

        public void SendClientNotify(object message)
        {
            SendMessage(_settings.ClientNotifyQueue, message);
        }

        private void SendMessage(string queue, object message)
        {
            using var channel = _connection.CreateModel();
            channel.QueueDeclare(queue: queue, durable: true, exclusive: false, autoDelete: false, arguments: null);

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
            channel.BasicPublish(exchange: "", routingKey: queue, basicProperties: null, body: body);
        }
    }
}
