using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.ServiceContracts.Momo;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Momo;

public class MomoService : IMomoService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IOptions<MomoOptionModel> _options;
    private readonly HttpClient _httpClient;
    private readonly ILogger<MomoService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public MomoService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IOptions<MomoOptionModel> options,
        HttpClient httpClient,
        ILogger<MomoService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _options = options;
        _httpClient = httpClient;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<MomoCreatePaymentResponseModel> CreatePaymentAsync(OrderInfo model)
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

            var order = await _unitOfWork.GetRepositoryByEntity<Order>()
                .GetQueryable()
                .FirstOrDefaultAsync(o => o.Id == model.OrderId);

            if (order == null)
            {
                return null;
            }

            var orderInfo = $"{userPersonName} - Order: {order.Code}";
            var amount = order.TotalPrice;

            // ✅ Generate Payment Code
            var paymentCode = GeneratePaymentCode("PAY");

            var newPayment = new Payment
            {
                Id = Guid.NewGuid(),
                Code = paymentCode,
                Amount = amount,
                UserId = Guid.Parse(currentUserId),
                OrderId = model.OrderId,
                PersonName = userPersonName,
                Status = PaymentStatus.PENDING,
                Method = PaymentMethod.MOMO,
                CreatedDate = DateTime.UtcNow
            };

            await _unitOfWork.GetRepositoryByEntity<Payment>().AddAsync(newPayment);
            await _unitOfWork.SaveChangesAsync();

            var rawData =
                $"accessKey={_options.Value.AccessKey}" +
                $"&amount={amount}" +
                $"&extraData=" +
                $"&ipnUrl={_options.Value.NotifyUrl}" +
                $"&orderId={model.OrderId}" +
                $"&orderInfo={orderInfo}" +
                $"&partnerCode={_options.Value.PartnerCode}" +
                $"&redirectUrl={_options.Value.ReturnUrl}" +
                $"&requestId={model.OrderId}" +
                $"&requestType={_options.Value.RequestType}";

            var signature = ComputeHmacSha256(rawData, _options.Value.SecretKey);

            var requestData = new
            {
                accessKey = _options.Value.AccessKey,
                partnerCode = _options.Value.PartnerCode,
                requestType = _options.Value.RequestType,
                notifyUrl = _options.Value.NotifyUrl,
                redirectUrl = _options.Value.ReturnUrl,
                ipnUrl = _options.Value.NotifyUrl,
                orderId = model.OrderId,
                amount = amount.ToString(),
                orderInfo = orderInfo,
                requestId = model.OrderId,
                extraData = "",
                signature = signature
            };

            var jsonRequest = JsonSerializer.Serialize(requestData);
            Console.WriteLine($"[DEBUG] JSON Request: {jsonRequest}");
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_options.Value.MomoApiUrl, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Momo API returned an error: {response.StatusCode}");
            }

            var momoResponse = JsonSerializer.Deserialize<MomoCreatePaymentResponseModel>(responseContent,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            Console.WriteLine($"[DEBUG] Momo API Response: {responseContent}");
            return momoResponse;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreatePaymentAsync");
            return null;
        }
    }
    
    public MomoExecuteResponseModel PaymentExecuteAsync(IQueryCollection collection)
    {
        var amount = collection.First(s => s.Key == "amount").Value;
        var orderInfo = collection.First(s => s.Key == "orderInfo").Value;
        var orderId = collection.First(s => s.Key == "orderId").Value;
        var personName = collection.First(s => s.Key == "personName").Value;
        var userId = collection.First(s => s.Key == "userId").Value;
        return new MomoExecuteResponseModel()
        {
            Amount = amount,
            OrderId = orderId,
            OrderInfo = orderInfo,
            PersonName = personName,
            UserId = userId
        };
    }

    private string ComputeHmacSha256(string rawData, string secretKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        return BitConverter.ToString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawData))).Replace("-", "").ToLower();
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null)
        {
            throw new UnauthorizedAccessException("User not found.");
        }

        return user.PersonName;
    }

    protected virtual string GeneratePaymentCode(string entityPrefix, int length = 6)
    {
        var now = DateTime.UtcNow;
        var sequence = Guid.NewGuid().ToString().Substring(0, length);
        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }
}