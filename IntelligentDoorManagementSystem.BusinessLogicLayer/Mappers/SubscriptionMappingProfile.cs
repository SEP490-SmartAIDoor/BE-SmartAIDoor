using AutoMapper;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Mappers
{
    public class SubscriptionMappingProfile : Profile
    {
        public SubscriptionMappingProfile()
        {
            CreateMap<CreateOrUpdateSubscriptionRequest, Subscription>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ReverseMap();

            CreateMap<Subscription, SubscriptionResponse>()
                .ForMember(dest => dest.ParentSubscriptionId, opt => opt.MapFrom(src => src.ParentSubscriptionId))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.SubscriptionName, opt => opt.MapFrom(src => src.SubscriptionName))
                .ForMember(dest => dest.PackageType, opt => opt.MapFrom(src => src.PackageType))
                .ForMember(dest => dest.MinEmployees, opt => opt.MapFrom(src => src.MinEmployees))
                .ForMember(dest => dest.MaxEmployees, opt => opt.MapFrom(src => src.MaxEmployees))
                .ForMember(dest => dest.SubscriptionType, opt => opt.MapFrom(src => src.SubscriptionType))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.DeviceCount, opt => opt.MapFrom(src => src.DeviceCount))
                .ForMember(dest => dest.BasePrice, opt => opt.MapFrom(src => src.BasePrice))
                .ForMember(dest => dest.DurationMonths, opt => opt.MapFrom(src => src.DurationMonths))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.CompanyType, opt => opt.MapFrom(src => src.CompanyType));
        }
    }
}
