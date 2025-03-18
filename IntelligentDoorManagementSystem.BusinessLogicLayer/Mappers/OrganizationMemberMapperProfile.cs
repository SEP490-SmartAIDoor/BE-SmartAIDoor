using AutoMapper;
using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using BusinessLogicLayer.Models.Responses.OrganzationMemberResponse;
using DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Mappers
{
    public class OrganizationMemberMapperProfile : Profile
    {
        public OrganizationMemberMapperProfile()
        {
            CreateMap<OrganizationMember, OrganizationMemberResponse>()
            .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src => src.Organization.OrganizationName))
            .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.User.PersonName))
            .ForMember(dest => dest.UserEmail, opt => opt.MapFrom(src => src.User.Email));

            CreateMap<CreateOrganizationMemberRequest, OrganizationMember>();
            CreateMap<UpdateOrganizationMemberRequest, OrganizationMember>();
        }
    }
}
