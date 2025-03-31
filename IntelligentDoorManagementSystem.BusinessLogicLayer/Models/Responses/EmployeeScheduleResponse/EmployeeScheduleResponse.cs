using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

public record EmployeeScheduleResponse(
    Guid ScheduleID,
    Guid EmployeeID,
    Guid LocationID,
    string LocationAddress,
    DateTime Timestamp,
    TimeSpan StartTime,
    TimeSpan EndTime,
    DateTime? StartDate,
    DateTime? EndDate,
    string Title,
    ScheduleType ScheduleType
)
{
    public EmployeeScheduleResponse() : this(default, default, default, default, default
        , default, default, default, default, default, default)
    {
    }
}