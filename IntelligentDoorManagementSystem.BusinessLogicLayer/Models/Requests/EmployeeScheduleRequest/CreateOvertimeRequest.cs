using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Models.Requests.EmployeeScheduleRequest
{
    public class CreateOvertimeRequest
    {
        public Guid EmployeeId { get; set; }
        public DateTime Date { get; set; }    // ngày OT
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        [Required(ErrorMessage = "Reason is required")]
        public string Reason { get; set; }
    }
}
