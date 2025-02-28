using DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.EmployeeFaceResponse
{
    public class EmployeeFaceResponse
    {
        public Guid Id { get; set; }
        public string FaceImageURL { get; set; }
        public FaceQuality Quality { get; set; }
        public FaceStatus Status { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
    }
}
