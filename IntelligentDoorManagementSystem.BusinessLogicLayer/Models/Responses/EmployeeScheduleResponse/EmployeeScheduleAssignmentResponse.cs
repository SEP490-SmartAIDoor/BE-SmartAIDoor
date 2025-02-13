using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

public record EmployeeScheduleAssignmentResponse(
    Guid AssignmentId,
    Guid TimeSlotId,
    DateTime AssignedDate,
    TimeSlotLocationResponse TimeSlot
)
{
    public EmployeeScheduleAssignmentResponse() : this(default, default, default, default)
    {
    }
}