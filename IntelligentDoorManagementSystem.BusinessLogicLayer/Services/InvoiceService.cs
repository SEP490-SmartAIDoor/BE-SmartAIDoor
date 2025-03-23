using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.InvoiceRequest;
using BusinessLogicLayer.ServiceContracts;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<InvoiceService> _logger;

        public InvoiceService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<InvoiceService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<BaseResponse<InvoiceResponse>> GetInvoiceByOrderIdAsync(Guid orderId)
        {
            try
            {
                var invoice = await _unitOfWork.InvoiceRepository.GetQueryable()
                    .Include(i => i.Order)
                    .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .Include(i => i.Order.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(i => i.Payment)
                    .FirstOrDefaultAsync(i => i.OrderID == orderId);

                if (invoice == null)
                    return BaseResponse<InvoiceResponse>.ErrorResult("Không tìm thấy hóa đơn.");

                var response = _mapper.Map<InvoiceResponse>(invoice);
                return BaseResponse<InvoiceResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                return BaseResponse<InvoiceResponse>.ErrorResult("Đã có lỗi xảy ra khi lấy hóa đơn.");
            }
        }

        public async Task<BaseResponse<List<InvoiceResponse>>> GetInvoicesByCompanyIdAsync(Guid companyId)
        {
            try
            {
                var invoices = await _unitOfWork.InvoiceRepository.GetQueryable()
                    .Include(i => i.Order)
                    .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .Include(i => i.Order.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(i => i.Payment)
                    .Where(i => i.Order.CompanyId == companyId)
                    .ToListAsync();

                if (invoices == null || invoices.Count == 0)
                    return BaseResponse<List<InvoiceResponse>>.ErrorResult("Không tìm thấy hóa đơn cho công ty này.");

                var response = _mapper.Map<List<InvoiceResponse>>(invoices);
                return BaseResponse<List<InvoiceResponse>>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                return BaseResponse<List<InvoiceResponse>>.ErrorResult("Đã có lỗi xảy ra khi lấy hóa đơn.");
            }
        }
    }
}