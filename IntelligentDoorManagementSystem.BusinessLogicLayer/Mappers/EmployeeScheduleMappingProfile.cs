using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class EmployeeScheduleMappingProfile : Profile
{
    public EmployeeScheduleMappingProfile()
    {
        CreateMap<EmployeeSchedule, EmployeeScheduleResponse>()
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.Employee.EmployeeName))
            .ForMember(dest => dest.Position, opt => opt.MapFrom(src => src.Employee.Position))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Employee.Status));

        CreateMap<TimeSlot, TimeSlotLocationResponse>()
            .ForMember(dest => dest.TimeSlotID, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.LocationAddress, opt => opt.MapFrom(src => src.Location.Address));

        CreateMap<CreateOrUpdateEmployeeScheduleRequest, EmployeeSchedule>();
        CreateMap<UpdateTimeSlotLocationRequest, TimeSlot>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());

        CreateMap<CreateTimeSlotLocationRequest, TimeSlot>();
    }
}