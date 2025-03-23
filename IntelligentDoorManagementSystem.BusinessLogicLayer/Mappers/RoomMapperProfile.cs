using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers;

public class RoomMapperProfile : Profile
{
    public RoomMapperProfile()
    {
        CreateMap<Room, RoomResponse>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.LocationID, opt => opt.MapFrom(src => src.LocationID))
            .ForMember(dest => dest.CompanyID, opt => opt.MapFrom(src => src.Location.CompanyID))
            .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.Location.Company.OrganizationID))
            .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Location.Company.CompanyName))
            .ForMember(dest => dest.OrganizationName,
                opt => opt.MapFrom(src => src.Location.Company.Organization.OrganizationName))
            .ForMember(dest => dest.RoomNumber, opt => opt.MapFrom(src => src.RoomNumber))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.RoomType, opt => opt.MapFrom(src => src.RoomType))
            .ForMember(dest => dest.Capacity, opt => opt.MapFrom(src => src.Capacity))
            .ForMember(dest => dest.Floor, opt => opt.MapFrom(src => src.Floor));

        CreateMap<RoomRequest, Room>()
            .ForMember(dest => dest.LocationID, opt => opt.MapFrom(src => src.CompanyID))
            .ForMember(dest => dest.RoomNumber, opt => opt.MapFrom(src => src.RoomNumber))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.RoomType, opt => opt.MapFrom(src => src.RoomType))
            .ForMember(dest => dest.Capacity, opt => opt.MapFrom(src => src.Capacity))
            .ForMember(dest => dest.Floor, opt => opt.MapFrom(src => src.Floor));
    }
}