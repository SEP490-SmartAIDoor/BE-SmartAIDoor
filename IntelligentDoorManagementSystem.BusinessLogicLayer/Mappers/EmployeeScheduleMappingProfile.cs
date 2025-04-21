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
            .ForMember(dest => dest.LocationID, opt => opt.MapFrom(src => src.LocationID))
            .ForMember(dest => dest.LocationAddress, opt => opt.MapFrom(src => 
                src.Employee != null && src.Employee.Company != null && src.Employee.Company.Location != null ? 
                    $"{src.Employee.Company.Location.Address}, {(src.Employee.Company.Location.District != null ? src.Employee.Company.Location.District + ", " : "")}{src.Employee.Company.Location.City}" : 
                    string.Empty));

        CreateMap<CreateEmployeeScheduleRequest, EmployeeSchedule>();

        CreateMap<UpdateEmployeeScheduleRequest, EmployeeSchedule>();
    }
}