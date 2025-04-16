using AutoMapper;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers
{
    public class OrderMappingProfile : Profile
    {
        public OrderMappingProfile()
        {
            CreateMap<OrderRequest, Order>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.OrderStatus, opt => opt.Ignore())
                .ForMember(dest => dest.OrderSubscriptions, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.Ignore())
                .ForMember(dest => dest.TotalDevices, opt => opt.Ignore());

            CreateMap<Order, OrderResponse>()
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus.ToString()))
                .ForMember(dest => dest.SubscriptionIDs,
                    opt => opt.MapFrom(src => src.OrderSubscriptions.Select(os => os.SubscriptionId).ToList()))
                .ForMember(dest => dest.Subscriptions,
                    opt => opt.MapFrom(src => src.OrderSubscriptions.Select(os => os.Subscription).ToList()))
                .ForMember(dest => dest.OrganizationId,
                    opt => opt.MapFrom(src => src.Company.OrganizationID))
                .ForMember(dest => dest.CompanyName,
                    opt => opt.MapFrom(src => src.Company.CompanyName))
                .ForMember(dest => dest.OrganizationName,
                    opt => opt.MapFrom(src => src.Company.Organization.OrganizationName))
                .ForMember(dest => dest.TotalMaxEmployees,
                    opt => opt.MapFrom(src => src.OrderSubscriptions.Sum(os => os.Subscription.MaxEmployees)))
                .ForMember(dest => dest.TotalDevices,
                    opt => opt.MapFrom(src => src.OrderSubscriptions.Sum(os => os.Subscription.DeviceCount)))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    double devicePrice = context.Items.ContainsKey("DevicePrice") ? (double)context.Items["DevicePrice"] : 0;
                    double monthlyPrice = src.TotalPrice - (src.TotalDevices * devicePrice);
                    return monthlyPrice < 0 ? 0 : monthlyPrice;
                }));

            CreateMap<Company, CompanyResponse>();

            CreateMap<Organization, OrganizationResponse>();

            CreateMap<Subscription, SubscriptionResponse>();
        }
    }
}