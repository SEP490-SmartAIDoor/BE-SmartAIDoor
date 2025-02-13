using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.LocationRequest;
using BusinessLogicLayer.Models.Responses.LocationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class LocationMappingProfile : Profile
    {
        public LocationMappingProfile()
        {
            CreateMap<CreateOrUpdateLocationRequest, Location>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.Ignore())
                .ForMember(dest => dest.CompanyID,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Address,
                    opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.City,
                    opt => opt.MapFrom(src => src.City))
                .ForMember(dest => dest.District,
                    opt => opt.MapFrom(src => src.District))
                .ForMember(dest => dest.CreatedDate,
                    opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy,
                    opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedDate,
                    opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedBy,
                    opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted,
                    opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.Company,
                    opt => opt.Ignore())
                .ForMember(dest => dest.TimeSlots,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Rooms,
                    opt => opt.Ignore());

            CreateMap<Location, LocationResponse>()
                .ForMember(dest => dest.Id,
                    opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code,
                    opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.CompanyID,
                    opt => opt.MapFrom(src => src.CompanyID))
                .ForMember(dest => dest.Address,
                    opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.City,
                    opt => opt.MapFrom(src => src.City))
                .ForMember(dest => dest.District,
                    opt => opt.MapFrom(src => src.District))
                .ForMember(dest => dest.CreatedDate,
                    opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy,
                    opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.LastUpdatedDate,
                    opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy,
                    opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.IsDeleted,
                    opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.TimeSlots,
                    opt => opt.MapFrom(src => src.TimeSlots));
        }
    }
}