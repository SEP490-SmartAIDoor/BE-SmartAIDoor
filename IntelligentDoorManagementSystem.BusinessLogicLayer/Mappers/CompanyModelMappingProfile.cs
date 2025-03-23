using AutoMapper;
using BusinessLogicLayer.Models.Responses.CompanyModelResponse;
using DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyModelMappingProfile : Profile
    {
        public CompanyModelMappingProfile()
        {
            CreateMap<CompanyModel, CompanyModelResponse>()
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));

            CreateMap<CompanyModel, TrainingModelInfo>()
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
                .ForMember(dest => dest.TotalFaces, opt => opt.MapFrom(src => src.TotalFacesCount))
                .ForMember(dest => dest.TotalEmployees, opt => opt.MapFrom(src => src.TotalEmployeesCount));
        }
    }
}
