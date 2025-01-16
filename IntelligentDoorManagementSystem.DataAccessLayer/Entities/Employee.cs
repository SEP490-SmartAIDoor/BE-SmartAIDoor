using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Employee : BaseEntity
{
    public Guid CompanyID { get; set; }
    public string EmployeeName { get; set; }
    public string EmployeeEmail { get; set; }
    public string PhoneNumber { get; set; }
    public EmployeeStatus Status { get; set; }
    public EmployeePosition Position { get; set; }
    
    public virtual ICollection<EmployeeFace> EmployeeFaces { get; set; }
    public virtual Company Company { get; set; }
    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual ICollection<EmployeeSchedule> EmployeeSchedules { get; set; }
}