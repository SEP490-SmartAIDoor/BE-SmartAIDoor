using AutoMapper;
using BusinessLogicLayer.Models.Requests.AccessLogRequest;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class AccessLogMapperProfile : Profile
{
    public AccessLogMapperProfile()
    {
        CreateMap<AccessLog, AccessLogResponse>()
            .ForMember(dest => dest.GateID, opt => opt.MapFrom(src => src.GateID))  // Gán từ entity
            .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src => src.Employee != null
                ? src.Employee.CompanyID
                : (Guid?)null))
            .ForMember(dest => dest.Employee, opt => opt.MapFrom(src => src.Employee))
            .ForMember(dest => dest.GateName, opt => opt.MapFrom(src => src.Gate.GateName))
            .ForMember(dest => dest.RoomName,
            opt => opt.MapFrom(src =>
                src.Gate.RoomGates
                    .Select(rg => rg.Room.RoomNumber)
                    .FirstOrDefault()
            ));
        CreateMap<AccessLogRequest, AccessLog>();
    }
}