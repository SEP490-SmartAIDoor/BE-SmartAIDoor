namespace BusinessLogicLayer.Models.Requests.TimeSlotRequest;

public class UpdateTimeSlotLocationRequest : BaseRequest
{
    public Guid LocationID { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}