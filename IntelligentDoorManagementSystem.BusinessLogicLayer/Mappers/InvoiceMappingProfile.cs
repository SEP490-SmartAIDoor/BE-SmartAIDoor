using AutoMapper;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BusinessLogicLayer.Mappers
{
    public class InvoiceMappingProfile : Profile
    {
        public InvoiceMappingProfile()
        {
            CreateMap<Invoice, InvoiceResponse>()
                .ForMember(dest => dest.OrderId, opt => opt.MapFrom(src => src.OrderID))
                .ForMember(dest => dest.PaymentId, opt => opt.Ignore())
                .ForMember(dest => dest.PaymentStatus, opt => opt.Ignore())
                .ForMember(dest => dest.OrderStatus, opt => opt.Ignore())
                .ForMember(dest => dest.PaymentMethod, opt => opt.Ignore())
                .ForMember(dest => dest.OrderCode, opt => opt.Ignore())
                .ForMember(dest => dest.CompanyName, opt => opt.Ignore())
                .ForMember(dest => dest.OrganizationName, opt => opt.Ignore())
                .ForMember(dest => dest.TotalMaxEmployees, opt => opt.Ignore())
                .ForMember(dest => dest.TotalDevices, opt => opt.Ignore())
                .ForMember(dest => dest.TotalPrice, opt => opt.Ignore())
                .ForMember(dest => dest.Subscriptions, opt => opt.Ignore())
                .AfterMap((src, dest) =>
                {
                    dest.PaymentId = src.Payment != null ? src.Payment.Id : Guid.Empty;
                    dest.PaymentStatus = src.Payment != null
                        ? src.Payment.Status.ToString()
                        : string.Empty;
                    dest.OrderStatus = src.Order != null
                        ? src.Order.OrderStatus.ToString()
                        : string.Empty;
                    dest.PaymentMethod = src.Payment != null
                        ? src.Payment.Method.ToString()
                        : string.Empty;
                    dest.OrderCode = src.Order != null
                        ? src.Order.Code
                        : string.Empty;
                    if (src.Order?.Company != null)
                    {
                        dest.CompanyName = src.Order.Company.CompanyName ?? string.Empty;
                        if (src.Order.Company.Organization != null)
                        {
                            dest.OrganizationName = src.Order.Company.Organization.OrganizationName ?? string.Empty;
                        }
                    }

                    if (src.Order != null)
                    {
                        dest.TotalMaxEmployees = src.Order.TotalMaxEmployees;
                        dest.TotalDevices = src.Order.TotalDevices;
                        dest.TotalPrice = src.Order.TotalPrice;
                    }

                    if (src.Order?.OrderSubscriptions != null)
                    {
                        dest.Subscriptions = src.Order.OrderSubscriptions
                            .Select(os => new SubscriptionResponse
                            {
                                SubscriptionName = os.Subscription.SubscriptionName,
                                PackageType = os.Subscription.PackageType,
                                MaxEmployees = os.Subscription.MaxEmployees,
                                DeviceCount = os.Subscription.DeviceCount,
                                Description = os.Subscription.Description,
                                DurationMonths = os.Subscription.DurationMonths
                            })
                            .ToList();
                    }
                    else
                    {
                        dest.Subscriptions = new List<SubscriptionResponse>();
                    }
                });
        }
    }
}