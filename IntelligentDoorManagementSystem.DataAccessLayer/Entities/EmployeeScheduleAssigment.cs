namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class EmployeeScheduleAssigment : BaseEntity
{
    public Guid EmployeeScheduleId { get; set; }
    public Guid TimeSlotId { get; set; }
    public DateTime AssignedDate { get; set; } // Ngày được phân ca

    public virtual EmployeeSchedule EmployeeSchedule { get; set; }
    public virtual TimeSlot TimeSlot { get; set; }
}