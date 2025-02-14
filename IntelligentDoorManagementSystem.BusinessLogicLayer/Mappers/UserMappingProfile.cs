using AutoMapper;
using BusinessLogicLayer.Models.Requests.UserRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        CreateMap<ApplicationUser, UserResponse>().ReverseMap();

        CreateMap<ApplicationUser, UserDetailResponse>()
            .ForMember(dest => dest.UserRoles, opt => opt.MapFrom(src => src.UserRoles))
            .ForMember(dest => dest.Orders, opt => opt.MapFrom(src => src.Orders))
            .ForMember(dest => dest.Organizations, opt => opt.MapFrom(src => src.Organizations))
            .ForMember(dest => dest.SupportTickets, opt => opt.MapFrom(src => src.SupportTickets));

        CreateMap<UserRole, UserRoleResponse>()
            .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role.RoleName));

        CreateMap<Order, OrderResponse>()
            .ForMember(dest => dest.OrderType, opt => opt.MapFrom(src => src.OrderType.ToString()))
            .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus.ToString()))
            .ForMember(dest => dest.Subscription,
                opt => opt.MapFrom(src => src.OrderSubscriptions.FirstOrDefault().Subscription))
            .ForMember(dest => dest.OrderDetailID, opt => opt.Ignore())
            .ForMember(dest => dest.OrderDate, opt => opt.Ignore())
            .ForMember(dest => dest.TotalEmployees, opt => opt.Ignore())
            .ForMember(dest => dest.TotalDevices, opt => opt.Ignore())
            .ForMember(dest => dest.BasePrice, opt => opt.Ignore())
            .ForMember(dest => dest.AddonQuantity, opt => opt.Ignore());


        CreateMap<Organization, OrganizationResponse>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<SupportTicket, SupportTicketResponse>()
            .ForMember(dest => dest.TicketType, opt => opt.MapFrom(src => src.TicketType.ToString()));

        CreateMap<UpdateUserRequest, ApplicationUser>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.UserRoles, opt => opt.Ignore())
            .ForMember(dest => dest.Orders, opt => opt.Ignore())
            .ForMember(dest => dest.Organizations, opt => opt.Ignore())
            .ForMember(dest => dest.SupportTickets, opt => opt.Ignore());

        CreateMap<Subscription, SubscriptionResponse>()
            .ForMember(dest => dest.SubscriptionName, opt => opt.MapFrom(src => src.SubscriptionName))
            .ForMember(dest => dest.SubscriptionType, opt => opt.MapFrom(src => src.SubscriptionType))
            .ForMember(dest => dest.PackageType, opt => opt.MapFrom(src => src.PackageType))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description));
    }
}