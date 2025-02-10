namespace BusinessLogicLayer.Models.Requests.TimeSlotRequest;

public class TimeSlotRequest : BaseRequest
{
    public Guid? TimeSlotID { get; set; }
    public Guid LocationID { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
}