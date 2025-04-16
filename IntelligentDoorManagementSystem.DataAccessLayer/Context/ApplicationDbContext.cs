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
    public DbSet<Order> Orders { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<Room> Rooms { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<GateDevice> GateDevices { get; set; }
    public DbSet<RoomGate> RoomGates { get; set; }
    public DbSet<CompanyModel> CompanyModels { get; set; }
    public DbSet<OrderSubscription> OrderSubscription { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<OrganizationMember> OrganizationMembers { get; set; }
    public DbSet<UserDevice> UserDevices { get; set; }
    public DbSet<FeaturePricing> FeaturePricings { get; set; }
    public DbSet<SubscriptionFeature> SubscriptionFeatures { get; set; }
    public DbSet<OrderFeature> OrderFeatures { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Composite Key Configurations
        modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserID, ur.RoleID });

        // Enum Conversions
        ConfigureEnumConversions(modelBuilder);

        // Relationships
        ConfigureRelationships(modelBuilder);

        // Cấu hình quan hệ cho FeaturePricing
        ConfigureFeaturePricingRelationships(modelBuilder);

        // Seed data cho FeaturePricing
        SeedFeaturePricing(modelBuilder);
        SeedRoles(modelBuilder);
        SeedCompanyTypes(modelBuilder);
        SeedSubscriptions(modelBuilder);
        SeedAdminAccount(modelBuilder);
        SeedManagerAccount(modelBuilder);
        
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
        modelBuilder.Entity<Gate>().Property(g => g.Status)
            .HasConversion(new EnumToStringConverter<GateStatus>());
        modelBuilder.Entity<Order>().Property(o => o.OrderType)
            .HasConversion(new EnumToStringConverter<OrderType>());
        modelBuilder.Entity<Payment>().Property(p => p.Status)
            .HasConversion(new EnumToStringConverter<PaymentStatus>());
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
        modelBuilder.Entity<CompanyType>().Property(ct => ct.TypeName)
            .HasConversion(new EnumToStringConverter<TypeName>());
        modelBuilder
            .Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion(new EnumToStringConverter<PaymentStatus>());
        modelBuilder.Entity<Device>().Property(dv => dv.Status)
            .HasConversion(new EnumToStringConverter<DeviceStatus>());
        modelBuilder.Entity<Employee>().Property(dv => dv.LoginType)
            .HasConversion(new EnumToStringConverter<LoginType>());
        modelBuilder.Entity<OrganizationMember>().Property(om => om.MemberRole)
            .HasConversion(new EnumToStringConverter<OrganizationMemberRole>());

        // Thêm enum conversion cho FeatureType
        modelBuilder.Entity<FeaturePricing>().Property(fp => fp.FeatureType)
            .HasConversion(new EnumToStringConverter<FeatureType>());
    }

    private void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>()
            .HasMany(u => u.UserDevices)
            .WithOne(ud => ud.User)
            .HasForeignKey(ud => ud.UserID);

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

        modelBuilder.Entity<GateDevice>()
            .HasOne(da => da.Device)
            .WithMany(d => d.GateDevices)
            .HasForeignKey(da => da.DeviceID);

        modelBuilder.Entity<Device>()
            .HasOne(d => d.Company)
            .WithMany(c => c.Devices)
            .HasForeignKey(d => d.CompanyID);

        modelBuilder.Entity<GateDevice>()
            .HasOne(da => da.Gate)
            .WithMany(g => g.GateDevices)
            .HasForeignKey(da => da.GateID);

        modelBuilder.Entity<Device>()
            .HasOne(d => d.User)
            .WithMany(u => u.Devices)
            .HasForeignKey(d => d.UserID);

        modelBuilder.Entity<Device>()
            .HasMany(d => d.UserDevices)
            .WithOne(ud => ud.Device)
            .HasForeignKey(ud => ud.DeviceID);

        modelBuilder.Entity<RoomGate>()
            .HasOne(ga => ga.Gate)
            .WithMany(g => g.RoomGates)
            .HasForeignKey(da => da.GateID);

        modelBuilder.Entity<RoomGate>()
            .HasOne(ga => ga.Room)
            .WithMany(g => g.RoomGates)
            .HasForeignKey(da => da.RoomID);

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

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Payment)
            .WithMany(p => p.Invoices)
            .HasForeignKey(i => i.PaymentID);

        modelBuilder.Entity<Subscription>()
            .HasOne(s => s.CompanyType)
            .WithMany(ct => ct.Subscriptions)
            .HasForeignKey(s => s.CompanyTypeID);


        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.ApplicationUser)
            .WithMany(u => u.Payments)
            .HasForeignKey(p => p.UserId);

        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.Order)
            .WithOne(o => o.Payment)
            .HasForeignKey<Payment>(p => p.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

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

    private void ConfigureFeaturePricingRelationships(ModelBuilder modelBuilder)
    {
        // Cấu hình quan hệ giữa SubscriptionFeature với Subscription và FeaturePricing
        modelBuilder.Entity<SubscriptionFeature>()
            .HasOne(sf => sf.Subscription)
            .WithMany(s => s.SubscriptionFeatures)
            .HasForeignKey(sf => sf.SubscriptionId);

        modelBuilder.Entity<SubscriptionFeature>()
            .HasOne(sf => sf.FeaturePricing)
            .WithMany(fp => fp.SubscriptionFeatures)
            .HasForeignKey(sf => sf.FeaturePricingId);

        // Cấu hình quan hệ giữa OrderFeature với Order và FeaturePricing
        modelBuilder.Entity<OrderFeature>()
            .HasOne(of => of.Order)
            .WithMany(o => o.OrderFeatures)
            .HasForeignKey(of => of.OrderId);

        modelBuilder.Entity<OrderFeature>()
            .HasOne(of => of.FeaturePricing)
            .WithMany(fp => fp.OrderFeatures)
            .HasForeignKey(of => of.FeaturePricingId);
    }

    private void SeedFeaturePricing(ModelBuilder modelBuilder)
    {
        // Seed data cho FeaturePricing với giá theo VND:
        // Employee Access = 10.000, Cloud Storage = 2.000.000, Device License = 2.000.000
        modelBuilder.Entity<FeaturePricing>().HasData(
            new FeaturePricing
            {
                Id = Guid.Parse("58c48184-ec5e-46c0-a4cb-68dce5564656"),
                FeatureName = "Employee Access",
                FeatureType = FeatureType.Employee,
                Price = 10000.0, // Giá 10.000 VND
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new FeaturePricing
            {
                Id = Guid.Parse("acb0dcbb-7348-4292-87f0-195104817c56"),
                FeatureName = "Cloud Storage",
                FeatureType = FeatureType.Cloud,
                Price = 2000000.0, // Giá 2.000.000 VND
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new FeaturePricing
            {
                Id = Guid.Parse("634ca964-38cb-4062-ba23-54349357ff40"),
                FeatureName = "Device License",
                FeatureType = FeatureType.Device,
                Price = 5000000.0, // Giá 2.000.000 VND
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new FeaturePricing
            {
                Id = Guid.Parse("6de93ae8-7b24-4747-9979-1cc1b93bb7aa"),
                FeatureName = "Mobile Maintenance",
                FeatureType = FeatureType.MobileMaintenance,
                Price = 0.0, // Giá 0 VND
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
    }

    private void SeedRoles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = Guid.Parse("09b0c504-bc5d-4d86-a34c-25069d35e7f3"),
                RoleName = "CUSTOMER",
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new Role
            {
                Id = Guid.Parse("9a369f91-9ebd-433e-9ab3-b0653ac2dc0b"),
                RoleName = "ADMIN",
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new Role
            {
                Id = Guid.Parse("2a1cb138-0e76-47bb-80a2-455805ed184c"),
                RoleName = "MANAGER",
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new Role
            {
                Id = Guid.Parse("2988a044-3811-4fca-8c80-e19f4d05946f"),
                RoleName = "EMPLOYEE",
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
    }

    private void SeedCompanyTypes(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CompanyType>().HasData(
            new CompanyType
            {
                Id = Guid.Parse("54e6aff2-4282-4392-a5b1-811fbcf96f8e"),
                TypeName = TypeName.SMALL,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new CompanyType
            {
                Id = Guid.Parse("0df5b900-c55c-4bbf-9978-d795117fef32"),
                TypeName = TypeName.MEDIUM,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new CompanyType
            {
                Id = Guid.Parse("3e2fa0ca-9f5f-417c-be78-57bae1173753"),
                TypeName = TypeName.LARGE,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new CompanyType
            {
                Id = Guid.Parse("d172788f-6847-492d-9583-aa605b4524ef"),
                TypeName = TypeName.ENTERPRISE,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
    }

    private void SeedSubscriptions(ModelBuilder modelBuilder)
    {
        // --- Các gói đăng ký 1 tháng ---
        // Lấy ID của các CompanyType đã có
        var smallCompanyTypeId = Guid.Parse("54e6aff2-4282-4392-a5b1-811fbcf96f8e"); // SMALL
        var mediumCompanyTypeId = Guid.Parse("0df5b900-c55c-4bbf-9978-d795117fef32"); // MEDIUM
        var largeCompanyTypeId = Guid.Parse("3e2fa0ca-9f5f-417c-be78-57bae1173753"); // LARGE

        // Tạo ID cho các gói 1 tháng
        var basicId = Guid.Parse("84163e2d-7aa1-453f-bd3c-957c26a7d59b");
        var standardId = Guid.Parse("afee7d66-99ad-4d00-b362-e624b562a8f0");
        var premiumId = Guid.Parse("480bf197-2ede-4582-ab16-4a6cdea8716a");

        // Giá của các tính năng (đơn vị VND)
        double employeePrice = 10000.0; // Employee Feature
        double devicePrice = 5000000.0; // Device Feature
        double cloudPrice = 2000000.0; // Cloud Feature
        double mobilePrice = 0.0; // Mobile Maintenance

        // Tính BasePrice cho gói 1 tháng
        int basicDurationMonths = 1;
        int basicMaxEmployees = 100;
        int basicDeviceCount = 10;
        double basicPrice = (basicDeviceCount * devicePrice) +
                            (basicDurationMonths * (basicMaxEmployees * employeePrice + cloudPrice + mobilePrice));

        int standardDurationMonths = 1;
        int standardMaxEmployees = 500;
        int standardDeviceCount = 30;
        double standardPrice = (standardDeviceCount * devicePrice) +
                               (standardDurationMonths *
                                (standardMaxEmployees * employeePrice + cloudPrice + mobilePrice));

        int premiumDurationMonths = 1;
        int premiumMaxEmployees = 1000;
        int premiumDeviceCount = 50;
        double premiumPrice = (premiumDeviceCount * devicePrice) +
                              (premiumDurationMonths *
                               (premiumMaxEmployees * employeePrice + cloudPrice + mobilePrice));

        modelBuilder.Entity<Subscription>().HasData(
            // Gói 1 tháng BASIC cho doanh nghiệp nhỏ
            new Subscription
            {
                Id = basicId,
                CompanyTypeID = smallCompanyTypeId,
                SubscriptionName = "Gói cơ bản",
                PackageType = PackageType.BASIC,
                MaxEmployees = basicMaxEmployees,
                Description = "Gói cơ bản dành cho doanh nghiệp nhỏ, tối ưu cho tối đa 100 nhân viên.",
                DeviceCount = basicDeviceCount,
                BasePrice = Math.Round(basicPrice, 2),
                DurationMonths = basicDurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            // Gói 1 tháng STANDARD cho doanh nghiệp vừa
            new Subscription
            {
                Id = standardId,
                CompanyTypeID = mediumCompanyTypeId,
                SubscriptionName = "Gói tiêu chuẩn",
                PackageType = PackageType.STANDARD,
                MaxEmployees = standardMaxEmployees,
                Description = "Gói tiêu chuẩn dành cho doanh nghiệp vừa, hỗ trợ tối đa 500 nhân viên.",
                DeviceCount = standardDeviceCount,
                BasePrice = Math.Round(standardPrice, 2),
                DurationMonths = standardDurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            // Gói 1 tháng PREMIUM cho doanh nghiệp lớn
            new Subscription
            {
                Id = premiumId,
                CompanyTypeID = largeCompanyTypeId,
                SubscriptionName = "Gói cao cấp",
                PackageType = PackageType.PREMIUM,
                MaxEmployees = premiumMaxEmployees,
                Description = "Gói cao cấp dành cho doanh nghiệp lớn, lý tưởng cho tối đa 1000 nhân viên.",
                DeviceCount = premiumDeviceCount,
                BasePrice = Math.Round(premiumPrice, 2),
                DurationMonths = premiumDurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );

        // Seed Subscription Features cho các gói 1 tháng
        SeedSubscriptionFeatures(modelBuilder, basicId, standardId, premiumId);

        // --- Các gói đăng ký 12 tháng (được chiết khấu 10%) ---
        // Tạo ID mới cho các gói 12 tháng
        var basic12Id = Guid.Parse("d5a7e3b4-8a70-4c1b-9e41-111111111111");
        var standard12Id = Guid.Parse("d5a7e3b4-8a70-4c1b-9e41-222222222222");
        var premium12Id = Guid.Parse("d5a7e3b4-8a70-4c1b-9e41-333333333333");

        int basic12DurationMonths = 12;
        int basic12MaxEmployees = 100;
        int basic12DeviceCount = 10;
        double discount = 0.9; // Giảm giá 10%

        // Tính phí thiết bị (không được giảm giá)
        double deviceFee = basic12DeviceCount * devicePrice;

        // Tính phí hàng tháng (áp dụng giảm giá)
        double monthlyFee = basic12DurationMonths * (basic12MaxEmployees * employeePrice + cloudPrice + mobilePrice);
        double discountedMonthlyFee = monthlyFee * discount;

        // Tổng phí = phí thiết bị + phí hàng tháng đã giảm giá
        double basic12Price = deviceFee + discountedMonthlyFee;

        // Tương tự cho gói Standard
        int standard12DurationMonths = 12;
        int standard12MaxEmployees = 500;
        int standard12DeviceCount = 30;

        deviceFee = standard12DeviceCount * devicePrice;
        monthlyFee = standard12DurationMonths * (standard12MaxEmployees * employeePrice + cloudPrice + mobilePrice);
        discountedMonthlyFee = monthlyFee * discount;
        double standard12Price = deviceFee + discountedMonthlyFee;

        // Tương tự cho gói Premium
        int premium12DurationMonths = 12;
        int premium12MaxEmployees = 1000;
        int premium12DeviceCount = 50;

        deviceFee = premium12DeviceCount * devicePrice;
        monthlyFee = premium12DurationMonths * (premium12MaxEmployees * employeePrice + cloudPrice + mobilePrice);
        discountedMonthlyFee = monthlyFee * discount;
        double premium12Price = deviceFee + discountedMonthlyFee;

        modelBuilder.Entity<Subscription>().HasData(
            // Gói 12 tháng BASIC cho doanh nghiệp nhỏ
            new Subscription
            {
                Id = basic12Id,
                CompanyTypeID = smallCompanyTypeId,
                SubscriptionName = "Gói cơ bản 12 tháng",
                PackageType = PackageType.BASIC,
                MaxEmployees = basic12MaxEmployees,
                Description =
                    "Gói cơ bản 12 tháng, tối ưu cho doanh nghiệp nhỏ với tối đa 100 nhân viên. Tiết kiệm 10% so với gói 1 tháng.",
                DeviceCount = basic12DeviceCount,
                BasePrice = Math.Floor(basic12Price / 1000000.0) * 1000000.0,
                DurationMonths = basic12DurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            // Gói 12 tháng STANDARD cho doanh nghiệp vừa
            new Subscription
            {
                Id = standard12Id,
                CompanyTypeID = mediumCompanyTypeId,
                SubscriptionName = "Gói tiêu chuẩn 12 tháng",
                PackageType = PackageType.STANDARD,
                MaxEmployees = standard12MaxEmployees,
                Description =
                    "Gói tiêu chuẩn 12 tháng, phù hợp cho doanh nghiệp vừa với tối đa 500 nhân viên. Tiết kiệm 10% so với gói 1 tháng.",
                DeviceCount = standard12DeviceCount,
                BasePrice = Math.Floor(standard12Price / 1000000.0) * 1000000.0,
                DurationMonths = standard12DurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            // Gói 12 tháng PREMIUM cho doanh nghiệp lớn
            new Subscription
            {
                Id = premium12Id,
                CompanyTypeID = largeCompanyTypeId,
                SubscriptionName = "Gói cao cấp 12 tháng",
                PackageType = PackageType.PREMIUM,
                MaxEmployees = premium12MaxEmployees,
                Description =
                    "Gói cao cấp 12 tháng, lý tưởng cho doanh nghiệp lớn với tối đa 1000 nhân viên. Tiết kiệm 10% so với gói 1 tháng.",
                DeviceCount = premium12DeviceCount,
                BasePrice = Math.Floor(premium12Price / 1000000.0) * 1000000.0,
                DurationMonths = premium12DurationMonths,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
        // Seed Subscription Features cho các gói 12 tháng
        SeedSubscriptionFeatures12Months(modelBuilder, basic12Id, standard12Id, premium12Id);
    }

    private void SeedSubscriptionFeatures(ModelBuilder modelBuilder, Guid basicId, Guid standardId, Guid premiumId)
    {
        // Các ID đã có của FeaturePricing
        var employeeFeatureId = Guid.Parse("58c48184-ec5e-46c0-a4cb-68dce5564656");
        var cloudFeatureId = Guid.Parse("acb0dcbb-7348-4292-87f0-195104817c56");
        var deviceFeatureId = Guid.Parse("634ca964-38cb-4062-ba23-54349357ff40");
        var mobileFeatureId = Guid.Parse("6de93ae8-7b24-4747-9979-1cc1b93bb7aa");

        modelBuilder.Entity<SubscriptionFeature>().HasData(
            // 1 tháng BASIC
            new SubscriptionFeature
            {
                Id = Guid.Parse("0f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = basicId,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("57bfa13c-177c-4b96-a68f-4f3b0b74cae6"),
                SubscriptionId = basicId,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("25d2e06d-9cc1-4fb7-ac37-6e9c6dbde0df"),
                SubscriptionId = basicId,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("7bd5fa69-1234-4dcd-9d0e-111111111111"),
                SubscriptionId = basicId,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },

            // 1 tháng STANDARD
            new SubscriptionFeature
            {
                Id = Guid.Parse("e40e9d8e-3c28-4c4b-b3f3-81a7864fc64c"),
                SubscriptionId = standardId,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("68d85e99-4d1b-48f5-81d2-2b4e32b996cd"),
                SubscriptionId = standardId,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("970944a9-a211-4255-8a9d-f48a62cae639"),
                SubscriptionId = standardId,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("7bd5fa69-1234-4dcd-9d0e-222222222222"),
                SubscriptionId = standardId,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },

            // 1 tháng PREMIUM
            new SubscriptionFeature
            {
                Id = Guid.Parse("fd36c253-f6fc-4b64-9ae9-5146b8feccee"),
                SubscriptionId = premiumId,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("f999e38f-7d55-4301-aa7c-6f31d0b8f651"),
                SubscriptionId = premiumId,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("b245bd08-b6f9-4b69-8bb5-4b247bb0ae1b"),
                SubscriptionId = premiumId,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("7bd5fa69-1234-4dcd-9d0e-333333333333"),
                SubscriptionId = premiumId,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
    }

    private void SeedSubscriptionFeatures12Months(ModelBuilder modelBuilder, Guid basic12Id, Guid standard12Id,
        Guid premium12Id)
    {
        // Sử dụng các ID đã có của FeaturePricing
        var employeeFeatureId = Guid.Parse("58c48184-ec5e-46c0-a4cb-68dce5564656");
        var cloudFeatureId = Guid.Parse("acb0dcbb-7348-4292-87f0-195104817c56");
        var deviceFeatureId = Guid.Parse("634ca964-38cb-4062-ba23-54349357ff40");
        var mobileFeatureId = Guid.Parse("6de93ae8-7b24-4747-9979-1cc1b93bb7aa");

        modelBuilder.Entity<SubscriptionFeature>().HasData(
            // 12 tháng BASIC
            new SubscriptionFeature
            {
                Id = Guid.Parse("1f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = basic12Id,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("2f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = basic12Id,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("3f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = basic12Id,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("4f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = basic12Id,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },

            // 12 tháng STANDARD
            new SubscriptionFeature
            {
                Id = Guid.Parse("5f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = standard12Id,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("6f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = standard12Id,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("7f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = standard12Id,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("8f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = standard12Id,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },

            // 12 tháng PREMIUM
            new SubscriptionFeature
            {
                Id = Guid.Parse("9f08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = premium12Id,
                FeaturePricingId = employeeFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("af08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = premium12Id,
                FeaturePricingId = deviceFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("bf08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = premium12Id,
                FeaturePricingId = cloudFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            },
            new SubscriptionFeature
            {
                Id = Guid.Parse("cf08349d-5bed-4c2d-932b-3482dbff418d"),
                SubscriptionId = premium12Id,
                FeaturePricingId = mobileFeatureId,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );
    }

    private void SeedAdminAccount(ModelBuilder modelBuilder)
    {
        // Định nghĩa ID cho tài khoản admin
        var adminUserId = Guid.Parse("2d9d341d-e5a8-40fa-a4a5-39d06e701829");

        // Lấy ID của role ADMIN đã seed (Role ADMIN được seed với ID "9a369f91-9ebd-433e-9ab3-b0653ac2dc0b")
        var adminRoleId = Guid.Parse("9a369f91-9ebd-433e-9ab3-b0653ac2dc0b");

        // Hash mật khẩu "Admin@2025" bằng BCrypt - giống như trong RegisterAsync
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Admin@2025");

        // Seed tài khoản admin trong ApplicationUser
        modelBuilder.Entity<ApplicationUser>().HasData(
            new ApplicationUser
            {
                Id = adminUserId,
                PersonName = "Administrator",
                Email = "admin@adsfo.ai",
                PasswordHash = hashedPassword,
                IsActive = true, // Đảm bảo IsActive = true để đăng nhập được
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );

        // Seed UserRole cho admin
        modelBuilder.Entity<UserRole>().HasData(new UserRole
        {
            Id = Guid.Parse("519bf601-eca8-4ed0-ba62-3a4e9daad1b3"),
            UserID = adminUserId,
            RoleID = adminRoleId,
            CreatedDate = DateTime.Now,
            IsDeleted = false
        });
    }
    private void SeedManagerAccount(ModelBuilder modelBuilder)
    {
        // Định nghĩa ID cho tài khoản manager
        var managerUserId = Guid.Parse("3e8f5b2c-f7b9-41fb-b5b6-48e17f8c2d39");

        // Lấy ID của role MANAGER đã seed
        var managerRoleId = Guid.Parse("2a1cb138-0e76-47bb-80a2-455805ed184c");

        // Hash mật khẩu "Manager@2025" bằng BCrypt
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Manager@2025");

        // Seed tài khoản manager trong ApplicationUser
        modelBuilder.Entity<ApplicationUser>().HasData(
            new ApplicationUser
            {
                Id = managerUserId,
                PersonName = "Manager",
                Email = "manager@adsfo.ai",
                PasswordHash = hashedPassword,
                IsActive = true,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            }
        );

        // Seed UserRole cho manager
        modelBuilder.Entity<UserRole>().HasData(new UserRole
        {
            Id = Guid.Parse("6a2cf702-fdb9-4ee1-cb73-4b5f8e9bd2c4"),
            UserID = managerUserId,
            RoleID = managerRoleId,
            CreatedDate = DateTime.Now,
            IsDeleted = false
        });
    }
}