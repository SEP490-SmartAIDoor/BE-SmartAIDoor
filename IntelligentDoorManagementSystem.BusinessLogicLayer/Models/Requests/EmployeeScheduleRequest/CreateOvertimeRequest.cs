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

        [Required(ErrorMessage = "Date is required")]
        public DateTime Date { get; set; }

        [Required(ErrorMessage = "Duration is required")]
        public TimeSpan Duration { get; set; }

        [Required(ErrorMessage = "Reason is required")]
        public string Reason { get; set; }
    }

}
