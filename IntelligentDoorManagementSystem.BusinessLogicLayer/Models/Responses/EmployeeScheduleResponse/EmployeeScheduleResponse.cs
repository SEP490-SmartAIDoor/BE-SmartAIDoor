using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

public record EmployeeScheduleResponse(
    Guid ScheduleID,
    Guid EmployeeID,
    string EmployeeName,
    EmployeePosition Position,
    EmployeeStatus Status,
    DateTime Timestamp,
    double WorkingHours,
    ScheduleType ScheduleType,
    List<EmployeeScheduleAssignmentResponse> ScheduleAssignments
)
{
    public EmployeeScheduleResponse() : this(default, default, default, default,
        default, default, default, default, default)
    {
    }
}