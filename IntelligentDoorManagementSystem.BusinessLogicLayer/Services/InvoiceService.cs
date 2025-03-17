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
                _logger.LogError(ex, "Lỗi khi lấy hóa đơn với OrderId: {OrderId}", orderId);
                return BaseResponse<InvoiceResponse>.ErrorResult("Đã có lỗi xảy ra khi lấy hóa đơn.");
            }
        }

        public Task<BaseResponse<List<InvoiceResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<InvoiceResponse>> GetByIdAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<List<InvoiceResponse>>> GetByIdsAsync(List<Guid> ids)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<InvoiceResponse>> CreateAsync(InvoiceRequest entity)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<List<InvoiceResponse>>> CreateRangeAsync(List<InvoiceRequest> entities)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<InvoiceResponse>> UpdateAsync(Guid id, InvoiceRequest entity)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<bool>> DeleteAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<BaseResponse<bool>> DeleteRangeAsync(List<Guid> ids)
        {
            throw new NotImplementedException();
        }

        public Task<BaseListResponse<InvoiceResponse>> GetPagedListAsync(Expression<Func<Invoice, bool>> filter = null,
            string searchTerm = "", string orderBy = null,
            string includeProperties = null, int pageIndex = 1, int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}