using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Mappers;

public class RegisterRequestToApplicationUserMappingProfile : Profile
{
    public RegisterRequestToApplicationUserMappingProfile()
    {
        CreateMap<RegisterRequest, ApplicationUser>()
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.PasswordHash, opt => opt.MapFrom(src => src.PasswordHash))
            .ForMember(dest => dest.PersonName, opt => opt.MapFrom(src => src.PersonName));
    }
}