using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeScheduleRequest
{
    public class DecisionOvertimeRequest
    {
        public bool IsApproved { get; set; }
        public string? Note { get; set; }  // lý do từ chối hoặc ghi chú
    }
}
