using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class FeaturePricingMappingProfile : Profile
{
    public FeaturePricingMappingProfile()
    {
        CreateMap<FeaturePricing, FeaturePricingResponse>()
            .ForMember(dest => dest.FeatureName, opt => opt.MapFrom(src => src.FeatureName))
            .ForMember(dest => dest.Price, opt => opt.MapFrom(src => src.Price))
            .ForMember(dest => dest.FeatureType, opt => opt.MapFrom(src => src.FeatureType))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
            .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
            .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate));
    }
}