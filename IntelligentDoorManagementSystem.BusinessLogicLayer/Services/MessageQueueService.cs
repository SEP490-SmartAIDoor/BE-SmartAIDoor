using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Configuration;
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
        private readonly IConnection _connection;
        private readonly string _trainingMessage;
        private readonly string _clientNotifyQueue;

        public MessageQueueService(IConfiguration config)
        {
            var factory = new ConnectionFactory()
            {
                HostName = config["RabbitMQ:Hostname"],
                Port = int.Parse(config["RabbitMQ:Port"]),
                UserName = config["RabbitMQ:Username"],
                Password = config["RabbitMQ:Password"]
            };

            _connection = factory.CreateConnection();
            _trainingMessage = config["RabbitMQ:TrainQueue"];
            _clientNotifyQueue = config["RabbitMQ:ClientNotifyQueue"];
        }

        public void SendTrainingRequest(object message)
        {
            SendMessage(_trainingMessage, message);
        }

        public void SendClientNotify(object message)
        {
            SendMessage(_clientNotifyQueue, message);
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
