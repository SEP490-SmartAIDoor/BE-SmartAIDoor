using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class EmployeeMappingProfile : Profile
{
    public EmployeeMappingProfile()
    {
        CreateMap<Employee, EmployeeResponse>()
            .ForMember(dest => dest.EmployeeFaces,
                opt => opt.MapFrom(src => src.EmployeeFaces));
        
        CreateMap<Employee, EmployeeDetailResponse>()
            .ForMember(dest => dest.EmployeeFaces,
                opt => opt.MapFrom(src => src.EmployeeFaces))
            .ForMember(dest => dest.EmployeeSchedules,
                opt => opt.MapFrom(src => src.EmployeeSchedules));
        
        CreateMap<EmployeeFace, EmployeeFaceResponse>();
        
        CreateMap<EmployeeSchedule, EmployeeScheduleResponse>();
    }
}