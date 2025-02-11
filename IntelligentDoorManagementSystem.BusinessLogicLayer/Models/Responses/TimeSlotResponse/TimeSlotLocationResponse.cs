namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

public record TimeSlotLocationResponse(
    Guid TimeSlotID,
    Guid LocationID,
    string LocationAddress,
    TimeSpan StartTime,
    TimeSpan EndTime,
    DayOfWeek DayOfWeek
)
{
    public TimeSlotLocationResponse() : this(default, default, default, default, default, default)
    {
    }
}