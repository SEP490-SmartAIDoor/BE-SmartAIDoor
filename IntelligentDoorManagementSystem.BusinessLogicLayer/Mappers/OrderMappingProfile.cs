using AutoMapper;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.Models.Responses.LocationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using OrderResponse = BusinessLogicLayer.Models.Responses.OrderResponse.OrderResponse;
using SubscriptionResponse =
    SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription.SubscriptionResponse;

namespace BusinessLogicLayer.Mappers
{
    public class OrderMappingProfile : Profile
    {
        public OrderMappingProfile()
        {
            // Map OrderRequest to Order
            CreateMap<OrderRequest, Order>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.OrderStatus, opt => opt.Ignore())
                .ForMember(dest => dest.OrderSubscriptions, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.Ignore())
                .ForMember(dest => dest.TotalDevices, opt => opt.Ignore());

            // Map Subscription to SubscriptionResponse
            CreateMap<Subscription, SubscriptionResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.SubscriptionName,
                    opt => opt.MapFrom(src => src.SubscriptionName ?? string.Empty))
                .ForMember(dest => dest.SubscriptionType, opt => opt.MapFrom(src => src.SubscriptionType))
                .ForMember(dest => dest.PackageType, opt => opt.MapFrom(src => src.PackageType))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description ?? string.Empty))
                .ForMember(dest => dest.DeviceCount, opt => opt.MapFrom(src => src.DeviceCount))
                .ForMember(dest => dest.BasePrice, opt => opt.MapFrom(src => src.BasePrice))
                .ForMember(dest => dest.MaxEmployees, opt => opt.MapFrom(src => src.MaxEmployees))
                .ForMember(dest => dest.DurationMonths, opt => opt.MapFrom(src => src.DurationMonths))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom(src =>
                    src.DurationMonths > 0 ? src.BasePrice / src.DurationMonths : 0.0));

            // Map Order to BusinessLogicLayer.Models.Responses.OrderResponse.OrderResponse
            CreateMap<Order, OrderResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.StartDate, opt => opt.MapFrom(src => src.StartDate))
                .ForMember(dest => dest.EndDate, opt => opt.MapFrom(src => src.EndDate))
                .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src => src.CompanyId))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.CompanyName : string.Empty))
                .ForMember(dest => dest.OrganizationId, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.OrganizationID : Guid.Empty))
                .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src =>
                    src.Company != null && src.Company.Organization != null
                        ? src.Company.Organization.OrganizationName
                        : string.Empty))
                .ForMember(dest => dest.SubscriptionIDs, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Select(os => os.Subscription.Id).ToList()
                        : new List<Guid>()))
                .ForMember(dest => dest.Subscriptions, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions
                            .Where(os => os.Subscription != null)
                            .Select(os => os.Subscription)
                            .ToList()
                        : new List<Subscription>()))
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MaxEmployees)
                        : 0))
                .ForMember(dest => dest.TotalDevices, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.DeviceCount)
                        : 0))
                .ForMember(dest => dest.Payment, opt => opt.MapFrom(src =>
                    src.Payment != null
                        ? new PaymentResponse
                        {
                            Id = src.Payment.Id,
                            Status = src.Payment.Status
                        }
                        : null))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom((src, dest, member, context) =>
                {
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

                    var totalMaxEmployees = src.OrderSubscriptions != null
                        ? src.OrderSubscriptions
                            .Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MaxEmployees)
                        : 0;

                    var hasSubscriptionWithoutType = src.OrderSubscriptions != null &&
                                                     src.OrderSubscriptions.Any(os =>
                                                         os.Subscription != null &&
                                                         !os.Subscription.SubscriptionType.HasValue &&
                                                         os.Subscription.DurationMonths >= 12);

                    if (hasSubscriptionWithoutType)
                    {
                        return Math.Floor(((mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice) * 12 * 0.9) / 1000000.0) * 1000000.0;
                    }

                    return mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice;
                }));

            // Map Order to SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.OrderResponse
            CreateMap<Order, SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                    OrderResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.OrderDetailID, opt => opt.Ignore())
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.TotalEmployees, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MaxEmployees)
                        : 0))
                .ForMember(dest => dest.TotalDevices, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.DeviceCount)
                        : 0))
                .ForMember(dest => dest.BasePrice, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.BasePrice)
                        : 0.0))
                .ForMember(dest => dest.OrderType, opt => opt.MapFrom(src => src.OrderType.ToString()))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus))
                .ForMember(dest => dest.AddonQuantity, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.CompanyName : string.Empty))
                .ForMember(dest => dest.StartDate, opt => opt.MapFrom(src => src.StartDate))
                .ForMember(dest => dest.EndDate, opt => opt.MapFrom(src => src.EndDate))
                .ForMember(dest => dest.Subscription, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null && src.OrderSubscriptions.Any(os => os.Subscription != null)
                        ? src.OrderSubscriptions
                            .Where(os => os.Subscription != null)
                            .Select(os => os.Subscription)
                            .FirstOrDefault()
                        : null))
                .ForMember(dest => dest.Payment, opt => opt.MapFrom(src =>
                    src.Payment != null
                        ? new PaymentResponse
                        {
                            Id = src.Payment.Id,
                            Status = src.Payment.Status
                        }
                        : null))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom((src, dest, member, context) =>
                {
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

                    var totalMaxEmployees = src.OrderSubscriptions != null
                        ? src.OrderSubscriptions
                            .Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MaxEmployees)
                        : 0;

                    var hasSubscriptionWithoutType = src.OrderSubscriptions != null &&
                                                     src.OrderSubscriptions.Any(os =>
                                                         os.Subscription != null &&
                                                         !os.Subscription.SubscriptionType.HasValue &&
                                                         os.Subscription.DurationMonths >= 12);

                    if (hasSubscriptionWithoutType)
                    {
                        return Math.Floor(((mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice) * 12 * 0.9) / 1000000.0) * 1000000.0;
                    }

                    return mobileMaintenancePrice + (totalMaxEmployees * employeePrice) + cloudPrice;
                }));

            // Map Company to CompanyResponse
            CreateMap<Company, CompanyResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.CompanyName ?? string.Empty))
                .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.Organization, opt => opt.MapFrom(src => src.Organization))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.Location, opt => opt.MapFrom(src => src.Location))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.Orders, opt => opt.MapFrom(src =>
                    src.Orders != null
                        ? src.Orders.Where(o => !o.IsDeleted).ToList()
                        : new List<Order>()));

            // Map Organization to OrganizationResponse
            CreateMap<Organization, OrganizationResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.OrganizationName,
                    opt => opt.MapFrom(src => src.OrganizationName ?? string.Empty))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? string.Empty))
                .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.PhoneNumber ?? string.Empty))
                .ForMember(dest => dest.TaxCode, opt => opt.MapFrom(src => src.TaxCode ?? string.Empty))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty));

            // Map Location to LocationResponse
            CreateMap<Location, LocationResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.CompanyID, opt => opt.MapFrom(src => src.CompanyID))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.City ?? string.Empty))
                .ForMember(dest => dest.District, opt => opt.MapFrom(src => src.District ?? string.Empty))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty));

            // Map Payment to PaymentResponse
            CreateMap<Payment, PaymentResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status));
        }
    }
}