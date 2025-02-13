using AutoMapper;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Mappers;

public class SubscriptionMappingProfile : Profile
{
    public SubscriptionMappingProfile()
    {
        CreateMap<CreateOrUpdateSubscriptionRequest, Subscription>()
            .ReverseMap()
            .ForMember(dest => dest.Id, opt => opt.Ignore());
        ;
        CreateMap<Subscription, SubscriptionResponse>()
            .ForMember(dest => dest.ParentSubscriptionId, opt => opt.MapFrom(src => src.ParentSubscriptionId));

    }
}
