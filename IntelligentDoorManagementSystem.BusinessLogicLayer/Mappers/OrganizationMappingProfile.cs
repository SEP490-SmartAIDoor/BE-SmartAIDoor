using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class OrganizationMappingProfile : Profile
    {
        public OrganizationMappingProfile()
        {
            CreateMap<CreateOrUpdateOrganizationRequest, Organization>().ReverseMap();
            CreateMap<Organization, OrganizationResponse>().ReverseMap();
        }
    }
}
