using AutoMapper;
using DataAccessLayer.Entities;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.Models.Responses.LocationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using OrderResponse = BusinessLogicLayer.Models.Responses.OrderResponse.OrderResponse;
using SubscriptionResponse = SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription.SubscriptionResponse;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyExpiryMappingProfile : Profile
    {
        public CompanyExpiryMappingProfile()
        {
            // Map Location to LocationResponse
            CreateMap<Location, LocationResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.CompanyID, opt => opt.MapFrom(src => src.CompanyID))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.City))
                .ForMember(dest => dest.District, opt => opt.MapFrom(src => src.District))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy));

            // Map Payment to PaymentResponse
            CreateMap<Payment, PaymentResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Amount, opt => opt.MapFrom(src => src.Amount))
                .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.UserId))
                .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.OrderId))
                .ForMember(dest => dest.PersonName, opt => opt.MapFrom(src => src.PersonName))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.Method, opt => opt.MapFrom(src => src.Method));

            // Map Subscription to SubscriptionResponse
            CreateMap<Subscription, SubscriptionResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.SubscriptionName, opt => opt.MapFrom(src => src.SubscriptionName))
                .ForMember(dest => dest.MaxEmployees, opt => opt.MapFrom(src => src.MaxEmployees))
                .ForMember(dest => dest.PackageType, opt => opt.MapFrom(src => src.PackageType))
                .ForMember(dest => dest.SubscriptionType, opt => opt.MapFrom(src => src.SubscriptionType))
                .ForMember(dest => dest.DeviceCount, opt => opt.MapFrom(src => src.DeviceCount))
                .ForMember(dest => dest.BasePrice, opt => opt.MapFrom(src => src.BasePrice))
                .ForMember(dest => dest.DurationMonths, opt => opt.MapFrom(src => src.DurationMonths))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.CompanyType, opt => opt.MapFrom(src => src.CompanyType))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    double devicePrice = context.Items.ContainsKey("DevicePrice") ? (double)context.Items["DevicePrice"] : 0;
                    double monthlyPrice = src.BasePrice - (src.DeviceCount * devicePrice);
                    return monthlyPrice < 0 ? 0 : monthlyPrice;
                }));

            // Map Company to CompanyExpiryResponse
            CreateMap<Company, CompanyExpiryResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.CompanyName))
                .ForMember(dest => dest.Location, opt => opt.MapFrom(src => src.Location))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate ?? DateTime.UtcNow))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate ?? DateTime.UtcNow))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty))
                .ForMember(dest => dest.Orders, opt => opt.MapFrom(src => src.Orders ?? new List<Order>()));

            // Map Order to OrderResponse with complete mapping for all properties
            CreateMap<Order, OrderResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src => src.CompanyId))
                .ForMember(dest => dest.StartDate, opt => opt.MapFrom(src => src.StartDate))
                .ForMember(dest => dest.EndDate, opt => opt.MapFrom(src => src.EndDate))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.CompanyName : string.Empty))
                .ForMember(dest => dest.OrganizationId, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.OrganizationID : Guid.Empty))
                .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src =>
                    src.Company != null && src.Company.Organization != null ?
                    src.Company.Organization.OrganizationName : string.Empty))
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.MapFrom(src => src.TotalMaxEmployees))
                .ForMember(dest => dest.TotalDevices, opt => opt.MapFrom(src => src.TotalDevices))
                .ForMember(dest => dest.SubscriptionIDs, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null ?
                    src.OrderSubscriptions.Where(os => os.Subscription != null)
                        .Select(os => os.Subscription.Id).ToList() :
                    new List<Guid>()))
                .ForMember(dest => dest.Subscriptions, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null ?
                    src.OrderSubscriptions.Where(os => os.Subscription != null)
                        .Select(os => os.Subscription).ToList() :
                    new List<Subscription>()))
                .ForMember(dest => dest.Payment, opt => opt.MapFrom(src => src.Payment))
                .ForMember(dest => dest.MonthlyPrice, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    double devicePrice = context.Items.ContainsKey("DevicePrice") ? (double)context.Items["DevicePrice"] : 0;
                    double monthlyPrice = src.TotalPrice - (src.TotalDevices * devicePrice);
                    return monthlyPrice < 0 ? 0 : monthlyPrice;
                }));
        }
    }
}