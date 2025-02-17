using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class EmployeeScheduleMappingProfile : Profile
{
    public EmployeeScheduleMappingProfile()
    {
        CreateMap<EmployeeSchedule, EmployeeScheduleResponse>()
            .ForMember(dest => dest.ScheduleID, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.EmployeeID, opt => opt.MapFrom(src => src.EmployeeID))
            .ForMember(dest => dest.LocationID, opt => opt.MapFrom(src => src.LocationID));

        CreateMap<CreateEmployeeScheduleRequest, EmployeeSchedule>();

        CreateMap<UpdateEmployeeScheduleRequest, EmployeeSchedule>();
    }
}