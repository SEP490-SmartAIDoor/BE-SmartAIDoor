using AutoMapper;
using DataAccessLayer.Entities;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyExpiryMappingProfile : Profile
    {
        public CompanyExpiryMappingProfile()
        {
            CreateMap<Company, CompanyExpiryResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.CompanyName))
                .ForMember(dest => dest.Location, opt => opt.MapFrom(src => src.Location))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.Orders, opt => opt.MapFrom(src => src.Orders));
        }
    }
}