using DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Company : BaseEntity
{
    public Guid OrganizationID { get; set; }
    public Guid CompanyTypeID { get; set; }
    public string CompanyName { get; set; }
    public int EmployeeCount { get; set; }
    public virtual Organization Organization { get; set; }
    public virtual Location Location { get; set; }
    public virtual ICollection<Employee> Employees { get; set; }
    public virtual CompanyType CompanyType { get; set; }
    public virtual ICollection<Order> Orders { get; set; }
    public virtual ICollection<CompanyModel> CompanyModels { get; set; }
    public virtual ICollection<Device> Devices { get; set; }
}