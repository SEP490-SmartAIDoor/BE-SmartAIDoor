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
            .ForMember(dest => dest.ScheduleID, opt => opt.MapFrom(src => src.Id)) // Sửa lại đ
            .ForMember(dest => dest.EmployeeID, opt => opt.MapFrom(src => src.EmployeeID))
            .ForMember(dest => dest.EmployeeName, opt => opt.MapFrom(src => src.Employee.EmployeeName))
            .ForMember(dest => dest.Position, opt => opt.MapFrom(src => src.Employee.Position))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Employee.Status))
            .ForMember(dest => dest.ScheduleAssignments, opt => opt.MapFrom(src => src.EmployeeScheduleAssigments));

        CreateMap<EmployeeScheduleAssigment, EmployeeScheduleAssignmentResponse>()
            .ForMember(dest => dest.AssignmentId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.TimeSlot, opt => opt.MapFrom(src => src.TimeSlot));

        CreateMap<TimeSlot, TimeSlotLocationResponse>()
            .ForMember(dest => dest.TimeSlotID, opt => opt.MapFrom(src => src.Id));

        CreateMap<CreateOrUpdateEmployeeScheduleRequest, EmployeeSchedule>();

        CreateMap<UpdateTimeSlotLocationRequest, TimeSlot>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());

        CreateMap<CreateTimeSlotLocationRequest, TimeSlot>();
    }
}