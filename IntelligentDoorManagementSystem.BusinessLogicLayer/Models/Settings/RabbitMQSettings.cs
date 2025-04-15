namespace IntelligentDoorManagementSystem.API
{
    public class RabbitMQSettings
    {
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "admin";
        public string Password { get; set; } = "admin123";
        public string TrainQueue { get; set; } = "train_model_queue";
        public string ClientNotifyQueue { get; set; } = "client_notify_queue";
    }
}
