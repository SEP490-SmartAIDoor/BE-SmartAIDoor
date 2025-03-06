using DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.EmployeeFaceResponse
{
    public class EmployeeFacesStatusResponse
    {
        public Guid EmployeeId { get; set; }
        public List<EmployeeFaceResponse> Faces { get; set; }
        public EmployeeFacesStatus Status { get; set; }
    }
}
