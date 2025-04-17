using DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeFaceRequest
{
    public class EmployeeFaceApprovalRequest
    {
        /// <summary>
        /// Trạng thái phê duyệt (Approve = Active, Decline = Failed)
        /// </summary>
        public FaceStatus Status { get; set; }
        public string? DeclineReason { get; set; }
    }
}
