using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

public record EmployeeScheduleResponse(
    Guid ScheduleID,
    Guid EmployeeID,
    Guid LocationID,
    DateTime Timestamp,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string Title,
    ScheduleType ScheduleType
)
{
    public EmployeeScheduleResponse() : this(default, default, default, default, default
        , default, default, default)
    {
    }
}