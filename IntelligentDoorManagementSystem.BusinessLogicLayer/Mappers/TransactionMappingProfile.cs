using AutoMapper;
using BusinessLogicLayer.Models.Momo;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.Mappers
{
    public class TransactionMappingProfile : Profile
    {
        public TransactionMappingProfile()
        {
            CreateMap<Transaction, TransactionResponse>()
                .ForMember(dest => dest.PaymentId, opt => opt.MapFrom(src => src.PaymentId))
                .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.OrderId))
                .ForMember(dest => dest.Amount, opt => opt.MapFrom(src => src.Amount))
                .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.OrderInfo, opt => opt.MapFrom(src => src.OrderInfo))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
                .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom(src => src.PaymentMethod.ToString())) // 🔥 Sửa lỗi ở đây!
                .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src => src.Order.CompanyId))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Order.Company.CompanyName))
                .ForMember(dest => dest.OrganizationId, opt => opt.MapFrom(src => src.Order.Company.Organization.Id))
                .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src => src.Order.Company.Organization.OrganizationName));
        }
    }
}