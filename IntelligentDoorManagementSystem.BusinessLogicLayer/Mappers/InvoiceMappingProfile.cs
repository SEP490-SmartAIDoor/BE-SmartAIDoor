using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers
{
    public class InvoiceMappingProfile : Profile
    {
        public InvoiceMappingProfile()
        {
            CreateMap<Invoice, InvoiceResponse>()
                .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.OrderID))
                .ForMember(dest => dest.InvoiceCode, opt => opt.MapFrom(src => src.InvoiceCode))
                .ForMember(dest => dest.InvoiceDate, opt => opt.MapFrom(src => src.InvoiceDate))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.PaymentId, opt => opt.Ignore())
                .ForMember(dest => dest.PaymentStatus, opt => opt.Ignore())
                .ForMember(dest => dest.OrderStatus, opt => opt.Ignore())
                .ForMember(dest => dest.PaymentMethod, opt => opt.Ignore())
                .ForMember(dest => dest.OrderCode, opt => opt.Ignore())
                .ForMember(dest => dest.CompanyName, opt => opt.Ignore())
                .ForMember(dest => dest.OrganizationName, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.Ignore())
                .ForMember(dest => dest.TotalDevices, opt => opt.Ignore())
                .ForMember(dest => dest.TotalPrice, opt => opt.Ignore())
                .ForMember(dest => dest.MonthlyPrice, opt => opt.Ignore())
                .ForMember(dest => dest.StartDate, opt => opt.Ignore())
                .ForMember(dest => dest.EndDate, opt => opt.Ignore())
                .ForMember(dest => dest.Subscriptions, opt => opt.Ignore())
                .ForMember(dest => dest.IsYearlyPrice, opt => opt.Ignore())
                .AfterMap((src, dest, context) =>
                {
                    dest.PaymentId = src.Payment != null ? src.Payment.Id : Guid.Empty;
                    dest.PaymentStatus = src.Payment != null
                        ? src.Payment.Status
                        : PaymentStatus.PENDING;
                    dest.OrderStatus = src.Order != null
                        ? src.Order.OrderStatus
                        : OrderStatus.PENDING;
                    dest.PaymentMethod = src.Payment != null
                        ? src.Payment.Method.ToString()
                        : string.Empty;
                    dest.OrderCode = src.Order != null
                        ? src.Order.Code
                        : string.Empty;
                    if (src.Order?.Company != null)
                    {
                        dest.CompanyName = src.Order.Company.CompanyName ?? string.Empty;
                        if (src.Order.Company.Organization != null)
                        {
                            dest.OrganizationName = src.Order.Company.Organization.OrganizationName ?? string.Empty;
                        }
                    }

                    if (src.Order != null)
                    {
                        dest.TotalMaxEmployees = src.Order.TotalMaxEmployees;
                        dest.TotalDevices = src.Order.TotalDevices;
                        dest.TotalPrice = src.Order.TotalPrice;
                        dest.StartDate = src.Order.StartDate;
                        dest.EndDate = src.Order.EndDate;

                        // Calculate MonthlyPrice and set IsYearlyPrice
                        double mobileMaintenancePrice = 0.0;
                        double employeePrice = 0.0;
                        double cloudPrice = 0.0;

                        if (context.TryGetItems(out var items) && items != null)
                        {
                            if (items.ContainsKey("MobileMaintenancePrice"))
                                mobileMaintenancePrice = (double)items["MobileMaintenancePrice"];
                            if (items.ContainsKey("EmployeePrice"))
                                employeePrice = (double)items["EmployeePrice"];
                            if (items.ContainsKey("CloudPrice"))
                                cloudPrice = (double)items["CloudPrice"];
                        }

                        var totalMaxEmployees = src.Order.TotalMaxEmployees;

                        var hasSubscriptionWithoutType = src.Order.OrderSubscriptions != null &&
                                                         src.Order.OrderSubscriptions.Any(os =>
                                                             os.Subscription != null &&
                                                             !os.Subscription.SubscriptionType.HasValue &&
                                                             os.Subscription.DurationMonths >= 12);

                        dest.IsYearlyPrice = hasSubscriptionWithoutType;

                        double basicPrice;
                        if (hasSubscriptionWithoutType)
                        {
                            basicPrice = (mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice) *
                                         12 * 0.9;
                        }
                        else
                        {
                            basicPrice = mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice;
                        }

                        dest.MonthlyPrice = Math.Floor(basicPrice / 1000000.0) * 1000000.0;
                    }

                    if (src.Order?.OrderSubscriptions != null)
                    {
                        dest.Subscriptions = src.Order.OrderSubscriptions
                            .Where(os => os.Subscription != null)
                            .Select(os => new SubscriptionResponse
                            {
                                SubscriptionName = os.Subscription.SubscriptionName,
                                PackageType = os.Subscription.PackageType,
                                SubscriptionType = os.Subscription.SubscriptionType,
                                MaxEmployees = os.Subscription.MaxEmployees,
                                DeviceCount = os.Subscription.DeviceCount,
                                Description = os.Subscription.Description,
                                DurationMonths = os.Subscription.DurationMonths,
                                BasePrice = os.Subscription.BasePrice,
                                MonthlyPrice = os.Subscription.DurationMonths > 0
                                    ? os.Subscription.BasePrice / os.Subscription.DurationMonths
                                    : 0.0,
                                CreatedBy = os.Subscription.CreatedBy,
                                CreatedDate = os.Subscription.CreatedDate ?? DateTime.MinValue,
                                CompanyTypeID = os.Subscription.CompanyTypeID
                            })
                            .ToList();
                    }
                    else
                    {
                        dest.Subscriptions = new List<SubscriptionResponse>();
                    }
                });
        }
    }
}