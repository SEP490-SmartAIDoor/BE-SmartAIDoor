using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Responses.EmployeeResponse
{
    public class EmployeeAccessResponse
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeEmail { get; set; }
        public EmployeeStatus Status { get; set; }
        public EmployeePosition Position { get; set; }
        public bool HasAccessPermission { get; set; }
        public bool HasScheduleToday { get; set; }
        public DateTime? ScheduleStartTime { get; set; }
        public DateTime? ScheduleEndTime { get; set; }
        public string AccessDeniedReason { get; set; }
        public Guid? AccessLogId { get; set; }
        public AccessLogResponse.AccessLogResponse? AccessLog { get; set; }
    }
}
