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
            CreateMap<Location, LocationResponse>().ReverseMap();
            CreateMap<CreateOrUpdateLocationRequest, Location>().ReverseMap();
        }
    }
}
