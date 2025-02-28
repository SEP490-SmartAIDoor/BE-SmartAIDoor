using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class InvoiceMappingProfile : Profile
{
    public InvoiceMappingProfile()
    {
        CreateMap<Invoice, InvoiceResponse>()
            .ForMember(dest => dest.PaymentStatus, opt => opt.MapFrom(src => src.PaymentStatus.ToString()))
            .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus.ToString()))
            .ForMember(dest => dest.Subscriptions, opt => opt.MapFrom(src => src.Order.OrderSubscriptions
                .Select(os => new SubscriptionResponse
                {
                    SubscriptionName = os.Subscription.SubscriptionName,
                    PackageType = os.Subscription.PackageType,
                    MaxEmployees = os.Subscription.MaxEmployees,
                    DeviceCount = os.Subscription.DeviceCount,
                    Description = os.Subscription.Description,
                    DurationMonths = os.Subscription.DurationMonths
                }).ToList()))
            .ForMember(dest => dest.TeamLogoUrl, opt => opt.MapFrom(src => "/path/to/team-logo.png")); // ✅ Đường dẫn logo
    }
}
