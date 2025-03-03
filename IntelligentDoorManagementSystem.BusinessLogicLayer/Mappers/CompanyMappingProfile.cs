using AutoMapper;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.Models.Responses.LocationResponse;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using OrderResponse = BusinessLogicLayer.Models.Responses.OrderResponse.OrderResponse;
using SubscriptionResponse =
    SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription.SubscriptionResponse;

namespace BusinessLogicLayer.Mappers
{
    public class CompanyMappingProfile : Profile
    {
        public CompanyMappingProfile()
        {
            // Map LocationResponse
            CreateMap<Location, LocationResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.City));

            // Map PaymentResponse
            CreateMap<Payment, PaymentResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status));

            // Map SubscriptionResponse
            CreateMap<Subscription, SubscriptionResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.SubscriptionName, opt => opt.MapFrom(src => src.SubscriptionName));

            // Map OrderResponse
            CreateMap<Order, OrderResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.UserID, opt => opt.MapFrom(src => src.UserID))
                .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.TotalPrice))
                .ForMember(dest => dest.OrderStatus, opt => opt.MapFrom(src => src.OrderStatus))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.StartDate, opt => opt.MapFrom(src => src.StartDate))
                .ForMember(dest => dest.EndDate, opt => opt.MapFrom(src => src.EndDate))
                .ForMember(dest => dest.CompanyId, opt => opt.MapFrom(src => src.CompanyId))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.CompanyName : string.Empty))
                .ForMember(dest => dest.OrganizationId, opt => opt.MapFrom(src =>
                    src.Company != null ? src.Company.OrganizationID : Guid.Empty))
                .ForMember(dest => dest.OrganizationName, opt => opt.MapFrom(src =>
                    src.Company != null && src.Company.Organization != null
                        ? src.Company.Organization.OrganizationName
                        : string.Empty))
                .ForMember(dest => dest.SubscriptionIDs, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Select(os => os.Subscription.Id).ToList()
                        : new List<Guid>()))
                .ForMember(dest => dest.Subscriptions, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Select(os => new SubscriptionResponse
                            {
                                Id = os.Subscription.Id,
                                SubscriptionName = os.Subscription.SubscriptionName
                            }).ToList()
                        : new List<SubscriptionResponse>()))
                .ForMember(dest => dest.TotalMinEmployees, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MinEmployees)
                        : 0))
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.MaxEmployees)
                        : 0))
                .ForMember(dest => dest.TotalDevices, opt => opt.MapFrom(src =>
                    src.OrderSubscriptions != null
                        ? src.OrderSubscriptions.Where(os => os.Subscription != null)
                            .Sum(os => os.Subscription.DeviceCount)
                        : 0))
                .ForMember(dest => dest.Payment, opt => opt.MapFrom(src =>
                    src.Payment != null
                        ? new PaymentResponse
                        {
                            Id = src.Payment.Id,
                            Status = src.Payment.Status
                        }
                        : null));

            // Map Company to CompanyResponse - now handling CompanyModels property
            CreateMap<Company, CompanyResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code ?? string.Empty))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.CompanyName ?? string.Empty))
                .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyTypeID, opt => opt.MapFrom(src => src.CompanyTypeID))
                .ForMember(dest => dest.Location, opt => opt.MapFrom(src => src.Location))
                .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => src.CreatedDate))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.CreatedBy ?? string.Empty))
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.MapFrom(src => src.LastUpdatedDate))
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.MapFrom(src => src.LastUpdatedBy ?? string.Empty))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => src.IsDeleted))
                .ForMember(dest => dest.Orders,
                    opt => opt.MapFrom(src => src.Orders != null ? src.Orders : new List<Order>()));

            // Map CreateOrUpdateCompanyRequest to Company
            CreateMap<CreateOrUpdateCompanyRequest, Company>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.Ignore())
                .ForMember(dest => dest.OrganizationID, opt => opt.MapFrom(src => src.OrganizationID))
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.CompanyName))
                .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedDate, opt => opt.Ignore())
                .ForMember(dest => dest.LastUpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.Organization, opt => opt.Ignore())
                .ForMember(dest => dest.Location, opt => opt.Ignore())
                .ForMember(dest => dest.Employees, opt => opt.Ignore())
                .ForMember(dest => dest.CompanyType, opt => opt.Ignore())
                .ForMember(dest => dest.Orders, opt => opt.Ignore())
                .ForMember(dest => dest.CompanyModels, opt => opt.Ignore()) // Added this line
                .ForMember(dest => dest.EmployeeCount, opt => opt.Ignore()); // Added this line
        }
    }
}