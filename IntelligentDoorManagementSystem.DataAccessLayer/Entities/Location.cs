namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Location : BaseEntity
{
    public Guid CompanyID { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string District { get; set; }

    public virtual Company Company { get; set; }
    public virtual ICollection<EmployeeSchedule> EmployeeSchedules { get; set; }
    public virtual ICollection<Room> Rooms { get; set; }
}
