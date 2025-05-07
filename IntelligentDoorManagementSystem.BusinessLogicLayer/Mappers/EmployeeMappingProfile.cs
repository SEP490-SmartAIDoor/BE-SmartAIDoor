using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class EmployeeMappingProfile : Profile
    {
        public EmployeeMappingProfile()
        {
            CreateMap<Employee, EmployeeResponseModel>()
                .ForMember(dest => dest.EmployeeFaces,
                    opt => opt.MapFrom(src => src.EmployeeFaces));

            CreateMap<Employee, EmployeeDetailResponse>()
                .ForMember(dest => dest.EmployeeFaces,
                    opt => opt.MapFrom(src => src.EmployeeFaces))
                .ForMember(dest => dest.EmployeeSchedules,
                    opt => opt.MapFrom(src => src.EmployeeSchedules))
                .ForMember(dest => dest.AccessLogs,
                    opt => opt.MapFrom(src => src.AccessLogs));

            CreateMap<EmployeeFace, EmployeeFaceResponse>();
            CreateMap<EmployeeSchedule, EmployeeScheduleResponse>();
            CreateMap<AccessLog, EmployeeAccessLogResponse>()
                .ForMember(dest => dest.GateName, opt => opt.MapFrom(src => src.Gate.GateName))
                .ForMember(dest => dest.RoomName,
                    opt => opt.MapFrom(src =>
                        src.Gate.RoomGates
                            .Select(rg => rg.Room.RoomNumber)
                            .FirstOrDefault()
                    ));

            CreateMap<EmployeeCreateOrUpdateRequest, Employee>()
                .ForMember(dest => dest.CompanyID,
                    opt => opt.MapFrom(src => src.CompanyId))
                .ForMember(dest => dest.EmployeeName,
                    opt => opt.MapFrom(src => src.EmployeeName))
                .ForMember(dest => dest.EmployeeEmail,
                    opt => opt.MapFrom(src => src.EmployeeEmail))
                .ForMember(dest => dest.PhoneNumber,
                    opt => opt.MapFrom(src => src.PhoneNumber))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.Position,
                    opt => opt.MapFrom(src => src.Position));
        }
    }
}
