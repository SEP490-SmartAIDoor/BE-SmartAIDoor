using AutoMapper;
using BusinessLogicLayer.Models.Requests.GateRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers;

public class GateMappingProfile : Profile
{
    public GateMappingProfile()
    {
        CreateMap<CreateOrUpdateGateRequest, Gate>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.GateStatus ?? GateStatus.ACTIVE))
            .ForMember(dest => dest.IsDeleted,
                opt => opt.MapFrom(src => false))
            .ForMember(dest => dest.CreatedDate,
                opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy,
                opt => opt.Ignore())
            .ForMember(dest => dest.Code,
                opt => opt.Ignore())
            .ForMember(dest => dest.RoomGates,
                opt => opt.Ignore())
            .ForMember(dest => dest.AccessLogs,
                opt => opt.Ignore())
            .ForMember(dest => dest.GateDevices,
                opt => opt.Ignore());

        CreateMap<Gate, GateDetailResponse>()
            .ForMember(dest => dest.GateID,
                opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.GateName,
                opt => opt.MapFrom(src => src.GateName))
            .ForMember(dest => dest.GateStatus,
                opt => opt.MapFrom(src => src.Status))
            .ForMember(dest => dest.Model,
                opt => opt.MapFrom(src => src.Model))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.Code, src => src.MapFrom(src => src.Code))
            .ForMember(dest => dest.GateAssignments,
                opt => opt.MapFrom(src => src.RoomGates));

        CreateMap<RoomGate, GateAssignmentResponse>()
            .ForMember(dest => dest.RoomID,
                opt => opt.MapFrom(src => src.RoomID))
            .ForMember(dest => dest.RoomNumber,
                opt => opt.MapFrom(src => src.Room.RoomNumber))
            .ForMember(dest => dest.Floor,
                opt => opt.MapFrom(src => src.Room.Floor))
            .ForMember(dest => dest.LocationName,
                opt => opt.MapFrom(src => src.Room.Location.Address))
            .ForMember(dest => dest.CompanyName,
                opt => opt.MapFrom(src => src.Room.Location.Company.CompanyName))
            .ForMember(dest => dest.OrganizationName,
                opt => opt.MapFrom(src => src.Room.Location.Company.Organization.OrganizationName));
    }
}