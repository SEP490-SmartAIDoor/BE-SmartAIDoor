using AutoMapper;
using BusinessLogicLayer.Models.Requests.CompanyTypeRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyTypeMappingProfile : Profile
    {
        public CompanyTypeMappingProfile()
        {
            CreateMap<CreateOrUpdateCompanyTypeRequest, CompanyType>().ReverseMap();
            CreateMap<CompanyTypeResponse, CompanyType>().ReverseMap();
        }
    }
}
