using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class GateMappingProfile : Profile
{
    public GateMappingProfile()
    {
        CreateMap<Gate, GateDetailResponse>()
            .ForMember(dest => dest.GateID, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.GateName, opt => opt.MapFrom(src => src.GateName))
            .ForMember(dest => dest.GateDirection, opt => opt.MapFrom(src => src.Direction))
            .ForMember(dest => dest.GateStatus, opt => opt.MapFrom(src => src.Status))
            .ForMember(dest => dest.Price, opt => opt.MapFrom(src => src.Price))
            .ForMember(dest => dest.Model, opt => opt.MapFrom(src => src.Model))
            .ForMember(dest => dest.PermissionLevel, opt => opt.MapFrom(src => src.PermissionLevel))
            .ForMember(dest => dest.LastMaintenanceDate, opt => opt.MapFrom(src => src.LastMaintenanceDate))
            .ForMember(dest => dest.TotalQuantity, opt => opt.MapFrom(src => src.TotalQuantity))
            .ForMember(dest => dest.TotalAssigned,
                opt => opt.MapFrom(src => src.DeviceAssigments.Sum(da => da.AssignedQuantity)))
            .ForMember(dest => dest.GateAssignments, opt => opt.MapFrom(src => src.GateAssignments));

        CreateMap<GateAssignment, GateAssignmentResponse>()
            .ForMember(dest => dest.RoomID, opt => opt.MapFrom(src => src.RoomID))
            .ForMember(dest => dest.RoomNumber, opt => opt.MapFrom(src => src.Room.RoomNumber))
            .ForMember(dest => dest.Floor, opt => opt.MapFrom(src => src.Room.Floor))
            .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Room.Location.Company.CompanyName))
            .ForMember(dest => dest.OrganizationName,
                opt => opt.MapFrom(src => src.Room.Location.Company.Organization.OrganizationName))
            .ForMember(dest => dest.InstallDate, opt => opt.MapFrom(src => src.InstallDate))
            .ForMember(dest => dest.AssignedQuantity, opt => opt.MapFrom(src => src.AssignedQuantity));
    }
}