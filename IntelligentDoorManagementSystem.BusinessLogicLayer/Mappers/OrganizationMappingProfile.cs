using AutoMapper;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers
{
    public class OrganizationMappingProfile : Profile
    {
        public OrganizationMappingProfile()
        {
            CreateMap<CreateOrUpdateOrganizationRequest, Organization>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.Ignore())
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.OrganizationName,
                    opt => opt.MapFrom(src => src.OrganizationName))
                .ForMember(dest => dest.Address,
                    opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.PhoneNumber,
                    opt => opt.MapFrom(src => src.PhoneNumber))
                .ForMember(dest => dest.TaxCode,
                    opt => opt.MapFrom(src => src.TaxCode))
                .ForMember(dest => dest.UserID,
                    opt => opt.Ignore())
                .ForMember(dest => dest.CreatedDate,
                    opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy,
                    opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedDate,
                    opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedBy,
                    opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted,
                    opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.ApplicationUser,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Companies,
                    opt => opt.Ignore());

            CreateMap<Organization, OrganizationResponse>()
                .ForMember(dest => dest.Id,
                    opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code,
                    opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.UserID,
                    opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.OrganizationName,
                    opt => opt.MapFrom(src => src.OrganizationName))
                .ForMember(dest => dest.Address,
                    opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.PhoneNumber,
                    opt => opt.MapFrom(src => src.PhoneNumber))
                .ForMember(dest => dest.TaxCode,
                    opt => opt.MapFrom(src => src.TaxCode))
                .ForMember(dest => dest.CreatedDate,
                    opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy,
                    opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.LastUpdatedDate,
                    opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy,
                    opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.IsDeleted,
                    opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.Companies,
                    opt => opt.MapFrom(src => src.Companies));
        }
    }
}