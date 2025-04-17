using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using DataAccessLayer.Repositories;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<InvoiceService> _logger;
        private readonly IDistributedCache _cache;
        private readonly IMemoryCache _memoryCache;

        public InvoiceService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<InvoiceService> logger,
            IDistributedCache cache,
            IMemoryCache memoryCache)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            _cache = cache;
            _memoryCache = memoryCache;
        }

        public async Task<BaseResponse<InvoiceResponse>> GetInvoiceByIdAsync(Guid invoiceId)
        {
            try
            {
                var cacheKey = $"Invoice_{invoiceId}";
                if (_memoryCache.TryGetValue(cacheKey, out InvoiceResponse cachedInvoice))
                {
                    return BaseResponse<InvoiceResponse>.SuccessResult(cachedInvoice);
                }

                var invoice = await _unitOfWork.InvoiceRepository.GetQueryable()
                    .Include(i => i.Order)
                    .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .Include(i => i.Order.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(i => i.Payment)
                    .FirstOrDefaultAsync(i => i.Id == invoiceId);

                if (invoice == null)
                {
                    return BaseResponse<InvoiceResponse>.ErrorResult("Không tìm thấy hóa đơn.");
                }

                var devicePrice = await GetDevicePriceAsync();
                var response =
                    _mapper.Map<InvoiceResponse>(invoice, opts => { opts.Items["DevicePrice"] = devicePrice; });

                _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(30));

                return BaseResponse<InvoiceResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                return BaseResponse<InvoiceResponse>.ErrorResult($"Đã có lỗi xảy ra khi lấy hóa đơn: {ex.Message}");
            }
        }

        public async Task<BaseResponse<InvoiceResponse>> GetInvoiceByOrderIdAsync(Guid orderId)
        {
            try
            {
                var cacheKey = $"Invoice_Order_{orderId}";
                if (_memoryCache.TryGetValue(cacheKey, out InvoiceResponse cachedInvoice))
                {
                    return BaseResponse<InvoiceResponse>.SuccessResult(cachedInvoice);
                }

                var invoice = await _unitOfWork.InvoiceRepository.GetQueryable()
                    .AsNoTracking()
                    .Include(i => i.Order)
                    .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .Include(i => i.Order.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(i => i.Payment)
                    .FirstOrDefaultAsync(i => i.OrderID == orderId);

                if (invoice == null)
                {
                    return BaseResponse<InvoiceResponse>.ErrorResult("Không tìm thấy hóa đơn.");
                }

                var devicePrice = await GetDevicePriceAsync();

                try
                {
                    var response =
                        _mapper.Map<InvoiceResponse>(invoice, opts => { opts.Items["DevicePrice"] = devicePrice; });

                    _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(30));

                    return BaseResponse<InvoiceResponse>.SuccessResult(response);
                }
                catch (Exception mapEx)
                {
                    throw new Exception($"Lỗi khi chuyển đổi dữ liệu hóa đơn: {mapEx.Message}", mapEx);
                }
            }
            catch (Exception ex)
            {
                return BaseResponse<InvoiceResponse>.ErrorResult($"Đã có lỗi xảy ra khi lấy hóa đơn: {ex.Message}");
            }
        }

        public async Task<BaseResponse<List<InvoiceResponse>>> GetInvoicesByCompanyIdAsync(Guid companyId)
        {
            try
            {
                var cacheKey = $"Invoices_Company_{companyId}";
                if (_memoryCache.TryGetValue(cacheKey, out List<InvoiceResponse> cachedInvoices))
                {
                    return BaseResponse<List<InvoiceResponse>>.SuccessResult(cachedInvoices);
                }

                var invoices = await _unitOfWork.InvoiceRepository.GetQueryable()
                    .AsNoTracking()
                    .Include(i => i.Order)
                    .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Organization)
                    .Include(i => i.Order.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(i => i.Payment)
                    .Where(i => i.Order.CompanyId == companyId)
                    .ToListAsync();

                if (invoices == null || invoices.Count == 0)
                {
                    return BaseResponse<List<InvoiceResponse>>.ErrorResult("Không tìm thấy hóa đơn cho công ty này.");
                }

                var devicePrice = await GetDevicePriceAsync();
                var response = new List<InvoiceResponse>();

                try
                {
                    foreach (var invoice in invoices)
                    {
                        var invoiceResponse = _mapper.Map<InvoiceResponse>(invoice,
                            opts => { opts.Items["DevicePrice"] = devicePrice; });
                        response.Add(invoiceResponse);
                    }

                    _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(15));

                    return BaseResponse<List<InvoiceResponse>>.SuccessResult(response);
                }
                catch (Exception mapEx)
                {
                    throw new Exception($"Lỗi khi chuyển đổi dữ liệu hóa đơn: {mapEx.Message}", mapEx);
                }
            }
            catch (Exception ex)
            {
                return BaseResponse<List<InvoiceResponse>>.ErrorResult(
                    $"Đã có lỗi xảy ra khi lấy hóa đơn: {ex.Message}");
            }
        }

        private async Task<double> GetDevicePriceAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var cacheKey = "DeviceFeaturePrice";

                if (_memoryCache.TryGetValue(cacheKey, out double cachedMemoryPrice))
                {
                    return cachedMemoryPrice;
                }

                var cachedPrice = await _cache.GetStringAsync(cacheKey, cancellationToken);
                if (!string.IsNullOrEmpty(cachedPrice) && double.TryParse(cachedPrice, out var price))
                {
                    _memoryCache.Set(cacheKey, price, TimeSpan.FromMinutes(30));
                    return price;
                }

                var deviceFeature = await _unitOfWork
                    .GetRepository<IFeaturePricingRepository>()
                    .GetQueryable()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted,
                        cancellationToken);

                if (deviceFeature == null)
                {
                    return 0;
                }

                await _cache.SetStringAsync(cacheKey, deviceFeature.Price.ToString(), new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
                }, cancellationToken);

                _memoryCache.Set(cacheKey, deviceFeature.Price, TimeSpan.FromHours(1));

                return deviceFeature.Price;
            }
            catch (Exception ex)
            {
                return 0;
            }
        }
    }
}