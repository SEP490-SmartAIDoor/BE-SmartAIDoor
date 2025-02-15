using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

public record EmployeeScheduleResponse(
    Guid ScheduleID,
    Guid EmployeeID,
    Guid LocationID,
    string EmployeeName,
    EmployeePosition Position,
    EmployeeStatus Status,
    DateTime Timestamp,
    double WorkingHours,
    ScheduleType ScheduleType
)
{
    public EmployeeScheduleResponse() : this(default, default, default, default, default,
        default, default, default, default)
    {
    }
}