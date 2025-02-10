namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

public record TimeSlotForEmployeeResponse(
    Guid TimeSlotID,
    Guid LocationID,
    string LocationAddress,
    DayOfWeek DayOfWeek
)
{
    public TimeSlotForEmployeeResponse() : this(default, default, default, default)
    {
    }
}