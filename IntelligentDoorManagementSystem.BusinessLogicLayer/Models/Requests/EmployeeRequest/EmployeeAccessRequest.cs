using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeRequest
{
    public class EmployeeAccessRequest
    {
        [Required]
        public Guid EmployeeId { get; set; }

        [Required]
        public Guid GateId { get; set; }

        public AccessType AccessType { get; set; } = AccessType.ENTRY;
    }
}
