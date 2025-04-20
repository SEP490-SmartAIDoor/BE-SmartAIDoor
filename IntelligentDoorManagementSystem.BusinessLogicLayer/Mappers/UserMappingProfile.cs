using AutoMapper;
using BusinessLogicLayer.Models.Requests.UserRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers;

public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        CreateMap<ApplicationUser, UserResponse>().ReverseMap();

        CreateMap<ApplicationUser, UserDetailResponse>()
            .ForMember(dest => dest.UserRoles, opt => opt.MapFrom(src => src.UserRoles))
            .ForMember(dest => dest.Orders, opt => opt.MapFrom(src => src.Orders))
            .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src =>
                src.Organizations != null && src.Organizations.Any()
                    ? src.Organizations.FirstOrDefault().OrganizationName
                    : null))
            .ForMember(dest => dest.Orders,
                opt => opt.MapFrom(src =>
                    src.Orders
                        .Where(o => !o.IsDeleted && o.OrderStatus != OrderStatus.PENDING)
                ))
            .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                src.Orders != null && src.Orders.Any()
                    ? src.Orders.FirstOrDefault().Company.CompanyName
                    : null));

        CreateMap<UserRole, UserRoleResponse>()
            .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role.RoleName));

        CreateMap<Order, OrderResponse>()
            .ForMember(dest => dest.OrderType, opt => opt.MapFrom(src => src.OrderType.ToString()))
            .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Company.CompanyName))
            .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src => src.Company.Organization.OrganizationName))
            .ForMember(dest => dest.StartDate, opt => opt.MapFrom(src => src.StartDate))
            .ForMember(dest => dest.EndDate, opt => opt.MapFrom(src => src.EndDate))
            .ForMember(dest => dest.Subscription,
                opt => opt.MapFrom(src =>
                    src.OrderStatus == OrderStatus.COMPLETED && src.OrderSubscriptions.Any()
                        ? src.OrderSubscriptions.FirstOrDefault().Subscription
                        : null))
            .ForMember(dest => dest.Payment, opt => opt.MapFrom(src => src.Payment))
            .ForMember(dest => dest.OrderDetailID, opt => opt.Ignore())
            .ForMember(dest => dest.TotalDevices, opt => opt.MapFrom(src => src.TotalDevices))
            .ForMember(dest => dest.TotalEmployees,
                opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null && src.OrderSubscriptions.Any()
                        ? src.OrderSubscriptions.First().Subscription.MaxEmployees
                        : 0))
            .ForMember(dest => dest.BasePrice, opt => opt.MapFrom(src => src.TotalPrice))
            .ForMember(dest => dest.AddonQuantity, opt => opt.Ignore());

        CreateMap<UpdateUserRequest, ApplicationUser>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.UserRoles, opt => opt.Ignore())
            .ForMember(dest => dest.Orders, opt => opt.Ignore())
            .ForMember(dest => dest.Organizations, opt => opt.Ignore());
        CreateMap<Payment, PaymentResponse>()
            .ReverseMap();
        CreateMap<Subscription, SubscriptionResponse>()
            .ForMember(dest => dest.SubscriptionName, opt => opt.MapFrom(src => src.SubscriptionName))
            .ForMember(dest => dest.SubscriptionType, opt => opt.MapFrom(src => src.SubscriptionType))
            .ForMember(dest => dest.PackageType, opt => opt.MapFrom(src => src.PackageType))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description));
    }
}