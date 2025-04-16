using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IMessageQueueService
    {
        void SendTrainingRequest(object message);
        void SendClientNotify(object message);
    }
}
