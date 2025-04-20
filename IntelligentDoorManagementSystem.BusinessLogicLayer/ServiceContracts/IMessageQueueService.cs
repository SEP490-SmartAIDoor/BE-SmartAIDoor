using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IMessageQueueService
    {
        Task<bool> IsAIServiceAvailableAsync();
        Task<bool> CheckQueueHasConsumersAsync();
        Task<bool> SendTrainingRequestAsync(object message);
        bool SendClientNotify(object message);
    }
}
