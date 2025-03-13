using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.NotificationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class NotificationMappingProfile : Profile
    {
        public NotificationMappingProfile()
        {
            CreateMap<Notification, NotificationResponse>()
                .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src =>
                    src.User.Organizations.FirstOrDefault().Companies.FirstOrDefault().Id
                ))
                .ForMember(dest => dest.OrganizationId, opt => opt.MapFrom(src =>
                    src.User.Organizations.FirstOrDefault().Id
                ))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                    src.User.Organizations.FirstOrDefault().Companies.FirstOrDefault().CompanyName
                ));
        }
    }
}