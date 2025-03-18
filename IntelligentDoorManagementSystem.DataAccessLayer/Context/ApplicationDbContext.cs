using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;

public class ApplicationDbContext : DbContext
{
    private readonly string _connectionString;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IConfiguration configuration) :
        base(options)
    {
        _connectionString = configuration.GetConnectionString("local");
    }

    public async Task<int> AsynSaveChangesAsync(CancellationToken cancellationToken)
    {
        return await base.SaveChangesAsync();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseMySql(
                _connectionString,
                new MySqlServerVersion(new Version(8, 0, 21)),
                mySqlOptions => mySqlOptions
                    .EnableRetryOnFailure(
                        maxRetryCount: 10,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null)
            );
        }
    }

    public DbSet<ApplicationUser> Users { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<AccessLog> AccessLogs { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<CompanyType> CompanyTypes { get; set; }
    public DbSet<Device> Devices { get; set; }
    public DbSet<EmployeeFace> EmployeeFaces { get; set; }
    public DbSet<EmployeeSchedule> EmployeeSchedules { get; set; }
    public DbSet<Gate> Gates { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<Location> Locations { get; set; }
    public DbSet<MaintenanceGate> MaintenanceGates { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<Room> Rooms { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<SupportTicket> SupportTickets { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<DeviceAssignment> DeviceAssignments { get; set; }
    public DbSet<GateAssignment> GateAssignments { get; set; }
    public DbSet<CompanyModel> CompanyModels { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<OrganizationMember> OrganizationMembers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Composite Key Configurations
        modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserID, ur.RoleID });

        // Enum Conversions
        ConfigureEnumConversions(modelBuilder);

        // Relationships
        ConfigureRelationships(modelBuilder);

        // Default Values
        modelBuilder.Entity<ApplicationUser>().Property(u => u.IsActive).HasDefaultValue(false);
        modelBuilder.Entity<AccessLog>().Property(al => al.AccessGranted).HasDefaultValue(false);
    }

    private void ConfigureEnumConversions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccessLog>().Property(al => al.AccessType)
            .HasConversion(new EnumToStringConverter<AccessType>());
        modelBuilder.Entity<Employee>().Property(e => e.Status)
            .HasConversion(new EnumToStringConverter<EmployeeStatus>());
        modelBuilder.Entity<Employee>().Property(e => e.Position)
            .HasConversion(new EnumToStringConverter<EmployeePosition>());
        modelBuilder.Entity<EmployeeSchedule>().Property(es => es.ScheduleType)
            .HasConversion(new EnumToStringConverter<ScheduleType>());
        modelBuilder.Entity<GateAssignment>().Property(g => g.AssignedGateDirection)
            .HasConversion(new EnumToStringConverter<GateDirection>());
        modelBuilder.Entity<Gate>().Property(g => g.Status)
            .HasConversion(new EnumToStringConverter<GateStatus>());
        modelBuilder.Entity<GateAssignment>().Property(g => g.AssignedPermissionLevel)
            .HasConversion(new EnumToStringConverter<PermissionLevel>());
        modelBuilder.Entity<MaintenanceGate>().Property(mg => mg.Status)
            .HasConversion(new EnumToStringConverter<MaintenanceStatus>());
        modelBuilder.Entity<Order>().Property(o => o.OrderType)
            .HasConversion(new EnumToStringConverter<OrderType>());
        modelBuilder.Entity<Payment>().Property(p => p.Status)
            .HasConversion(new EnumToStringConverter<PaymentStatus>());
        modelBuilder.Entity<Transaction>().Property(t => t.Status)
            .HasConversion(new EnumToStringConverter<PaymentTransactionStatus>());
        modelBuilder.Entity<Order>().Property(o => o.OrderStatus)
            .HasConversion(new EnumToStringConverter<OrderStatus>());
        modelBuilder.Entity<Organization>().Property(o => o.Status)
            .HasConversion(new EnumToStringConverter<OrganizationStatus>());
        modelBuilder.Entity<Room>().Property(r => r.RoomType)
            .HasConversion(new EnumToStringConverter<RoomType>());
        modelBuilder.Entity<Subscription>().Property(s => s.SubscriptionType)
            .HasConversion(new EnumToStringConverter<SubscriptionType>());
        modelBuilder.Entity<Subscription>().Property(s => s.PackageType)
            .HasConversion(new EnumToStringConverter<PackageType>());
        modelBuilder.Entity<SupportTicket>().Property(st => st.TicketType)
            .HasConversion(new EnumToStringConverter<TicketType>());
        modelBuilder.Entity<CompanyType>().Property(ct => ct.TypeName)
            .HasConversion(new EnumToStringConverter<TypeName>());
        modelBuilder
            .Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion(new EnumToStringConverter<PaymentStatus>());
        modelBuilder
            .Entity<Transaction>()
            .Property(t => t.Status)
            .HasConversion(new EnumToStringConverter<PaymentTransactionStatus>());
        modelBuilder.Entity<Device>().Property(dv => dv.Status)
            .HasConversion(new EnumToStringConverter<DeviceStatus>());
        modelBuilder.Entity<Notification>()
            .Property(n => n.NotificationType)
            .HasConversion(new EnumToStringConverter<NotificationType>());
        modelBuilder.Entity<Employee>().Property(dv => dv.LoginType)
            .HasConversion(new EnumToStringConverter<LoginType>());
        modelBuilder.Entity<OrganizationMember>().Property(om => om.MemberRole)
        .HasConversion(new EnumToStringConverter<OrganizationMemberRole>());
    }

    private void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserID);

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleID);

        modelBuilder.Entity<Organization>()
            .HasOne(o => o.ApplicationUser)
            .WithMany(u => u.Organizations)
            .HasForeignKey(o => o.UserID);

        modelBuilder.Entity<Company>()
            .HasOne(c => c.CompanyType)
            .WithMany(ct => ct.Companies)
            .HasForeignKey(c => c.CompanyTypeID);

        modelBuilder.Entity<Location>()
            .HasOne(l => l.Company)
            .WithOne(c => c.Location)
            .HasForeignKey<Location>(l => l.CompanyID);

        modelBuilder.Entity<Room>()
            .HasOne(r => r.Location)
            .WithMany(l => l.Rooms)
            .HasForeignKey(r => r.LocationID);

        modelBuilder.Entity<DeviceAssignment>()
            .HasOne(da => da.Device)
            .WithMany(d => d.DeviceAssignments)
            .HasForeignKey(da => da.DeviceID);

        modelBuilder.Entity<DeviceAssignment>()
            .HasOne(da => da.Gate)
            .WithMany(g => g.DeviceAssignments)
            .HasForeignKey(da => da.GateID);

        modelBuilder.Entity<GateAssignment>()
            .HasOne(ga => ga.Gate)
            .WithMany(g => g.GateAssignments)
            .HasForeignKey(da => da.GateID);

        modelBuilder.Entity<GateAssignment>()
            .HasOne(ga => ga.Room)
            .WithMany(g => g.GateAssignments)
            .HasForeignKey(da => da.RoomID);

        modelBuilder.Entity<MaintenanceGate>()
            .HasOne(mg => mg.Gate)
            .WithMany()
            .HasForeignKey(mg => mg.GateID);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Company)
            .WithMany(c => c.Employees)
            .HasForeignKey(e => e.CompanyID);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Customer)
            .WithMany(c => c.Employees)
            .HasForeignKey(e => e.CustomerID)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EmployeeFace>()
            .HasOne(ef => ef.Employee)
            .WithMany(e => e.EmployeeFaces)
            .HasForeignKey(ef => ef.EmployeeID);

        modelBuilder.Entity<EmployeeSchedule>()
            .HasOne(es => es.Employee)
            .WithMany(e => e.EmployeeSchedules)
            .HasForeignKey(es => es.EmployeeID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EmployeeSchedule>()
            .HasOne(es => es.Location)
            .WithMany(l => l.EmployeeSchedules)
            .HasForeignKey(es => es.LocationID);

        modelBuilder.Entity<EmployeeSchedule>()
            .HasIndex(es => new { es.EmployeeID, es.Timestamp, es.IsDeleted });

        modelBuilder.Entity<AccessLog>()
            .HasOne(al => al.Gate)
            .WithMany(g => g.AccessLogs)
            .HasForeignKey(al => al.GateID);

        modelBuilder.Entity<AccessLog>()
            .HasOne(al => al.Employee)
            .WithMany(e => e.AccessLogs)
            .HasForeignKey(al => al.EmployeeID);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.ApplicationUser)
            .WithMany(u => u.Orders)
            .HasForeignKey(o => o.UserID);

        modelBuilder
            .Entity<Order>()
            .HasOne(o => o.Company)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CompanyId);

        modelBuilder.Entity<OrderSubscription>()
            .HasKey(os => new { os.OrderId, os.SubscriptionId });

        modelBuilder.Entity<OrderSubscription>()
            .HasOne(os => os.Order)
            .WithMany(o => o.OrderSubscriptions)
            .HasForeignKey(os => os.OrderId);

        modelBuilder.Entity<OrderSubscription>()
            .HasOne(os => os.Subscription)
            .WithMany(s => s.OrderSubscriptions)
            .HasForeignKey(os => os.SubscriptionId);

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Order)
            .WithMany(o => o.Invoices)
            .HasForeignKey(i => i.OrderID);

        modelBuilder.Entity<Subscription>()
            .HasOne(s => s.CompanyType)
            .WithMany(ct => ct.Subscriptions)
            .HasForeignKey(s => s.CompanyTypeID);

        modelBuilder.Entity<Subscription>()
            .HasOne(s => s.ParentSubscription)
            .WithMany(s => s.ChildSubscriptions)
            .HasForeignKey(s => s.ParentSubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupportTicket>()
            .HasOne(st => st.Gate)
            .WithMany(g => g.SupportTickets)
            .HasForeignKey(st => st.GateID);

        modelBuilder.Entity<SupportTicket>()
            .HasOne(st => st.ApplicationUser)
            .WithMany(u => u.SupportTickets)
            .HasForeignKey(st => st.UserID);

        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.ApplicationUser)
            .WithMany()
            .HasForeignKey(p => p.UserId);

        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.Order)
            .WithOne(o => o.Payment)
            .HasForeignKey<Payment>(p => p.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Transaction>()
            .HasOne(t => t.ApplicationUser)
            .WithMany()
            .HasForeignKey(t => t.UserID);

        modelBuilder
            .Entity<Transaction>()
            .HasOne(t => t.Payment)
            .WithMany()
            .HasForeignKey(t => t.PaymentId);

        modelBuilder
            .Entity<Transaction>()
            .HasOne(t => t.Order)
            .WithMany()
            .HasForeignKey(t => t.OrderId);

        modelBuilder.Entity<CompanyModel>()
            .HasOne(cm => cm.Company)
            .WithMany(c => c.CompanyModels)
            .HasForeignKey(cm => cm.CompanyID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId);

        modelBuilder.Entity<OrganizationMember>()
            .HasOne(om => om.Organization)
            .WithMany(o => o.Members)
            .HasForeignKey(om => om.OrganizationId);

        modelBuilder.Entity<OrganizationMember>()
            .HasOne(om => om.User)
            .WithMany(u => u.OrganizationMemberships)
            .HasForeignKey(om => om.UserId);
    }
}