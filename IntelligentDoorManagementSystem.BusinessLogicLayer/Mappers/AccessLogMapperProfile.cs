using AutoMapper;
using BusinessLogicLayer.Models.Requests.AccessLogRequest;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class AccessLogMapperProfile : Profile
{
    public AccessLogMapperProfile()
    {
        CreateMap<AccessLog, AccessLogResponse>()
            .ForMember(dest => dest.Employee, opt => opt.MapFrom(src => src.Employee));
        CreateMap<AccessLogRequest, AccessLog>();
    }
}