using DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeFaceRequest
{
    public class UpdateFaceStatusRequest
    {
        public FaceStatus Status { get; set; }
    }
}
