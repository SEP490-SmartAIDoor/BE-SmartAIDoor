using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class InvoiceMappingProfile : Profile
    {
        public InvoiceMappingProfile()
        {
            CreateMap<Invoice, InvoiceResponse>()
                .ForMember(dest => dest.PaymentStatus,
                    opt => opt.MapFrom(src => src.Payment != null ? src.Payment.Status.ToString() : string.Empty))
                .ForMember(dest => dest.OrderStatus,
                    opt => opt.MapFrom(src => src.Order != null ? src.Order.OrderStatus.ToString() : string.Empty))
                .ForMember(dest => dest.PaymentMethod,
                    opt => opt.MapFrom(src => src.Payment != null ? src.Payment.Method.ToString() : string.Empty))
                .ForMember(dest => dest.OrderCode,
                    opt => opt.MapFrom(src => src.Order != null ? src.Order.Code : string.Empty))
                .ForMember(dest => dest.Subscriptions,
                    opt => opt.MapFrom(src => src.Order.OrderSubscriptions.Select(os => os.Subscription).ToList()))
                .ForMember(dest => dest.CompanyName,
                    opt => opt.MapFrom(src =>
                        (src.Order != null && src.Order.Company != null)
                            ? src.Order.Company.CompanyName
                            : string.Empty))
                .ForMember(dest => dest.OrganizationName,
                    opt => opt.MapFrom(src =>
                        (src.Order != null && src.Order.Company != null && src.Order.Company.Organization != null)
                            ? src.Order.Company.Organization.OrganizationName
                            : string.Empty))
                .ForMember(dest => dest.TotalMaxEmployees,
                    opt => opt.MapFrom(src => src.Order != null ? src.Order.TotalMaxEmployees : 0))
                .ForMember(dest => dest.TotalDevices,
                    opt => opt.MapFrom(src => src.Order != null ? src.Order.TotalDevices : 0))
                .ForMember(dest => dest.TotalPrice,
                    opt => opt.MapFrom(src => src.Order != null ? src.Order.TotalPrice : 0));
        }
    }
}