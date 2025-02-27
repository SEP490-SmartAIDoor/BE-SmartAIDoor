using AutoMapper;
using BusinessLogicLayer.Models.Responses.EmployeeFaceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Mappers
{
    public class EmployeeFaceMappingProfile : Profile
    {
        public EmployeeFaceMappingProfile()
        {
            CreateMap<EmployeeFace, EmployeeFaceResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.Quality, opt => opt.MapFrom(src => src.Quality))
                .ForMember(dest => dest.FaceImageURL, opt => opt.MapFrom(src => src.FaceImageURL));
        }
    }
}
