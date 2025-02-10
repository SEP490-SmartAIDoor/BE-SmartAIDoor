using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyMappingProfile : Profile
    {
        public CompanyMappingProfile()
        {
            CreateMap<CreateOrUpdateCompanyRequest, Company>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.Ignore())
                .ForMember(dest => dest.OrganizationID,
                    opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyTypeID,
                    opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.CompanyName,
                    opt => opt.MapFrom(src => src.CompanyName))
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
                .ForMember(dest => dest.Organization,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Location,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Employees,
                    opt => opt.Ignore())
                .ForMember(dest => dest.CompanyType,
                    opt => opt.Ignore());

            CreateMap<Company, CompanyResponse>()
                .ForMember(dest => dest.Id,
                    opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code,
                    opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.CompanyName,
                    opt => opt.MapFrom(src => src.CompanyName))
                .ForMember(dest => dest.OrganizationID,
                    opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyTypeID,
                    opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.Location,
                    opt => opt.MapFrom(src => src.Location))
                .ForMember(dest => dest.CreatedDate,
                    opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy,
                    opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.LastUpdatedDate,
                    opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy,
                    opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.IsDeleted,
                    opt => opt.MapFrom(src => src.IsDeleted));
        }
    }
}
