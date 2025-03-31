using DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class ApplicationUser : BaseEntity
{
    public string PersonName { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = false;

    public virtual ICollection<Employee> Employees { get; set; }
    public virtual ICollection<UserRole> UserRoles { get; set; }
    public virtual ICollection<Order> Orders { get; set; }
    public virtual ICollection<Organization> Organizations { get; set; }
    public virtual ICollection<SupportTicket> SupportTickets { get; set; }
    public virtual ICollection<Notification> Notifications { get; set; }
    public virtual ICollection<UserDevice> UserDevices { get; set; }
    public virtual ICollection<Device> Devices { get; set; }
    public virtual ICollection<OrganizationMember> OrganizationMemberships { get; set; }
    public virtual ICollection<Payment> Payments { get; set; }
}