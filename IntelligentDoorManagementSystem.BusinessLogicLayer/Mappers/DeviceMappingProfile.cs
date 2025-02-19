using AutoMapper;
using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Mappers;

public class DeviceMappingProfile : Profile
{
    public DeviceMappingProfile()
    {
        CreateMap<CreateOrUpdateDeviceRequest, Device>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.Status ?? DeviceStatus.AVAILABLE))
            .ForMember(dest => dest.TotalQuantity,
                opt => opt.MapFrom(src => src.Quantity))
            .ForMember(dest => dest.IsDeleted,
                opt => opt.MapFrom(src => false))
            .ForMember(dest => dest.CreatedDate,
                opt => opt.Ignore())
            .ForMember(dest => dest.Code,
                opt => opt.Ignore())
            .ForMember(dest => dest.DeviceAssignments,
                opt => opt.Ignore());

        CreateMap<Device, DeviceDetailResponse>()
            .ForMember(dest => dest.DeviceID,
                opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.DeviceName,
                opt => opt.MapFrom(src => src.DeviceName))
            .ForMember(dest => dest.SerialNumber,
                opt => opt.MapFrom(src => src.SerialNumber))
            .ForMember(dest => dest.Manufacturer,
                opt => opt.MapFrom(src => src.Manufacturer))
            .ForMember(dest => dest.Model,
                opt => opt.MapFrom(src => src.Model))
            .ForMember(dest => dest.Status,
                opt => opt.MapFrom(src => src.Status))
            .ForMember(dest => dest.Price,
                opt => opt.MapFrom(src => src.Price))
            .ForMember(dest => dest.ManufactureDate,
                opt => opt.MapFrom(src => src.ManufactureDate))
            .ForMember(dest => dest.LastMaintenanceDate,
                opt => opt.MapFrom(src => src.LastMaintenanceDate))
            .ForMember(dest => dest.TotalQuantity,
                opt => opt.MapFrom(src => src.TotalQuantity))
            .ForMember(dest => dest.TotalAssigned,
                opt => opt.MapFrom(src => src.DeviceAssignments.Sum(da => da.AssignedQuantity)))
            .ForMember(dest => dest.DeviceAssignments,
                opt => opt.MapFrom(src => src.DeviceAssignments));

        CreateMap<DeviceAssignment, DeviceAssignmentResponse>()
            .ForMember(dest => dest.GateID,
                opt => opt.MapFrom(src => src.Gate.Id))
            .ForMember(dest => dest.GateName,
                opt => opt.MapFrom(src => src.Gate.GateName))
            .ForMember(dest => dest.RoomNumber,
                opt => opt.MapFrom(src => src.Gate.GateAssignments.SingleOrDefault().Room.RoomNumber))
            .ForMember(dest => dest.Floor,
                opt => opt.MapFrom(src => src.Gate.GateAssignments.SingleOrDefault().Room.Floor))
            .ForMember(dest => dest.CompanyName,
                opt => opt.MapFrom(src => src.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.CompanyName))
            .ForMember(dest => dest.OrganizationName,
                opt => opt.MapFrom(src =>
                    src.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.Organization.OrganizationName))
            .ForMember(dest => dest.AssignedQuantity,
                opt => opt.MapFrom(src => src.AssignedQuantity))
            .ForMember(dest => dest.InstallDate,
                opt => opt.MapFrom(src => src.InstallDate));
    }
}