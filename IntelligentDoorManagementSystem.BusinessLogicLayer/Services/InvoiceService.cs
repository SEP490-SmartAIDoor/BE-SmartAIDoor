using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using DataAccessLayer.Repositories;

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

        private async Task<(double mobileMaintenancePrice, double employeePrice, double cloudPrice)>
            GetFeaturePricesAsync(CancellationToken cancellationToken = default)
        {
            var cacheKeyPrefix = "FeaturePrice_";
            var cacheKeys = new[]
            {
                $"{cacheKeyPrefix}{FeatureType.MobileMaintenance}",
                $"{cacheKeyPrefix}{FeatureType.Employee}",
                $"{cacheKeyPrefix}{FeatureType.Cloud}"
            };

            double mobileMaintenancePrice = 0.0;
            double employeePrice = 0.0;
            double cloudPrice = 0.0;

            // Kiểm tra cache
            var cachedPrices = new Dictionary<string, double>();
            foreach (var cacheKey in cacheKeys)
            {
                var cachedPrice = await _cache.GetStringAsync(cacheKey, cancellationToken);
                if (!string.IsNullOrEmpty(cachedPrice) && double.TryParse(cachedPrice, out var price))
                {
                    cachedPrices[cacheKey] = price;
                }
            }

            mobileMaintenancePrice =
                cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.MobileMaintenance}", 0.0);
            employeePrice = cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.Employee}", 0.0);
            cloudPrice = cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.Cloud}", 0.0);

            // Nếu thiếu bất kỳ giá nào, truy vấn cơ sở dữ liệu
            if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
            {
                var featurePricings = await _unitOfWork
                    .GetRepository<IFeaturePricingRepository>()
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(fp => !fp.IsDeleted &&
                                 (fp.FeatureType == FeatureType.MobileMaintenance ||
                                  fp.FeatureType == FeatureType.Employee ||
                                  fp.FeatureType == FeatureType.Cloud))
                    .ToDictionaryAsync(fp => fp.FeatureType.ToString(), fp => fp.Price, cancellationToken);

                mobileMaintenancePrice =
                    featurePricings.GetValueOrDefault(FeatureType.MobileMaintenance.ToString(), 0.0);
                employeePrice = featurePricings.GetValueOrDefault(FeatureType.Employee.ToString(), 0.0);
                cloudPrice = featurePricings.GetValueOrDefault(FeatureType.Cloud.ToString(), 0.0);

                // Ghi log nếu thiếu bản ghi
                if (mobileMaintenancePrice == 0.0)
                    _logger.LogWarning("Không tìm thấy FeaturePricing cho FeatureType.MobileMaintenance.");
                if (employeePrice == 0.0)
                    _logger.LogWarning("Không tìm thấy FeaturePricing cho FeatureType.Employee.");
                if (cloudPrice == 0.0)
                    _logger.LogWarning("Không tìm thấy FeaturePricing cho FeatureType.Cloud.");

                // Lưu vào cache
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
                };
                if (mobileMaintenancePrice > 0)
                    await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.MobileMaintenance}",
                        mobileMaintenancePrice.ToString(), cacheOptions, cancellationToken);
                if (employeePrice > 0)
                    await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.Employee}", employeePrice.ToString(),
                        cacheOptions, cancellationToken);
                if (cloudPrice > 0)
                    await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.Cloud}", cloudPrice.ToString(),
                        cacheOptions, cancellationToken);
            }

            return (mobileMaintenancePrice, employeePrice, cloudPrice);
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

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu hoặc giá bằng 0 cho một hoặc nhiều FeatureType: MobileMaintenance={MobileMaintenancePrice}, Employee={EmployeePrice}, Cloud={CloudPrice}",
                        mobileMaintenancePrice, employeePrice, cloudPrice);
                    return BaseResponse<InvoiceResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing.");
                }

                // Ánh xạ với giá FeaturePricing
                var response = _mapper.Map<InvoiceResponse>(invoice, opts =>
                {
                    opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                    opts.Items["EmployeePrice"] = employeePrice;
                    opts.Items["CloudPrice"] = cloudPrice;
                });

                _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(30));

                return BaseResponse<InvoiceResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy hóa đơn {InvoiceId}.", invoiceId);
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

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu hoặc giá bằng 0 cho một hoặc nhiều FeatureType: MobileMaintenance={MobileMaintenancePrice}, Employee={EmployeePrice}, Cloud={CloudPrice}",
                        mobileMaintenancePrice, employeePrice, cloudPrice);
                }

                // Ánh xạ với giá FeaturePricing
                var response = _mapper.Map<InvoiceResponse>(invoice, opts =>
                {
                    opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                    opts.Items["EmployeePrice"] = employeePrice;
                    opts.Items["CloudPrice"] = cloudPrice;
                });

                _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(30));

                return BaseResponse<InvoiceResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy hóa đơn cho OrderId {OrderId}.", orderId);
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

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu hoặc giá bằng 0 cho một hoặc nhiều FeatureType: MobileMaintenance={MobileMaintenancePrice}, Employee={EmployeePrice}, Cloud={CloudPrice}",
                        mobileMaintenancePrice, employeePrice, cloudPrice);
                }

                // Ánh xạ với giá FeaturePricing
                var response = invoices.Select(invoice =>
                    _mapper.Map<InvoiceResponse>(invoice, opts =>
                    {
                        opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                        opts.Items["EmployeePrice"] = employeePrice;
                        opts.Items["CloudPrice"] = cloudPrice;
                    })).ToList();

                _memoryCache.Set(cacheKey, response, TimeSpan.FromMinutes(15));

                return BaseResponse<List<InvoiceResponse>>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy hóa đơn cho CompanyId {CompanyId}.", companyId);
                return BaseResponse<List<InvoiceResponse>>.ErrorResult(
                    $"Đã có lỗi xảy ra khi lấy hóa đơn: {ex.Message}");
            }
        }
    }
}