using AutoMapper;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class OrderMappingProfile : Profile
    {
        public OrderMappingProfile()
        {
            // ✅ Map OrderRequest → Order
            CreateMap<OrderRequest, Order>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.OrderStatus, opt => opt.Ignore())
                .ForMember(dest => dest.OrderSubscriptions, opt => opt.Ignore()); // Many-to-Many handled separately

            // ✅ Map Order → OrderResponse
            CreateMap<Order, OrderResponse>()
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus.ToString()))
                .ForMember(dest => dest.SubscriptionIDs,
                    opt => opt.MapFrom(src => src.OrderSubscriptions.Select(os => os.SubscriptionId).ToList()))
                .ForMember(dest => dest.OrganizationId,
                    opt => opt.MapFrom(src => src.Company.OrganizationID))
                .ForMember(dest => dest.SubscriptionIDs,
                    opt => opt.MapFrom(src =>
                        src.OrderSubscriptions.Select(os => os.SubscriptionId)
                            .ToList()));
            
            CreateMap<Company, CompanyResponse>();
            CreateMap<Organization, OrganizationResponse>();
        }
    }
}