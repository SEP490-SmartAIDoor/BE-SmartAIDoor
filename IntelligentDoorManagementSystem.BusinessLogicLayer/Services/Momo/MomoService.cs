using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts.Momo;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Momo;

public class MomoService : IMomoService
{
    private readonly IOptions<MomoOptionModel> _options;
    private readonly HttpClient _httpClient;
    private IMomoService _momoServiceImplementation;

    public MomoService(IOptions<MomoOptionModel> options, HttpClient httpClient)
    {
        _options = options;
        _httpClient = httpClient;
    }

    public async Task<MomoCreatePaymentResponseModel> CreatePaymentAsync(OrderInfo model)
    {
        model.OrderInfomation = $"Khách hàng: {model.PersonName}. Nội dung: {model.OrderInfomation}";

        var rawData =
            $"accessKey={_options.Value.AccessKey}" +
            $"&amount={model.Amount}" +
            $"&extraData=" +
            $"&ipnUrl={_options.Value.NotifyUrl}" +
            $"&orderId={model.OrderId}" +
            $"&orderInfo={model.OrderInfomation}" +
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
            ipnUrl = _options.Value.NotifyUrl, // Fix: Thêm ipnUrl vào payload
            orderId = model.OrderId,
            amount = model.Amount.ToString(),
            orderInfo = model.OrderInfomation,
            requestId = model.OrderId,
            extraData = "",
            signature = signature
        };

        var jsonRequest = JsonSerializer.Serialize(requestData);
        var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

        // 🛠 Debug: Log rawData trước khi gửi request
        Console.WriteLine($"[DEBUG] Raw Data: {rawData}");
        Console.WriteLine($"[DEBUG] Signature: {signature}");

        var response = await _httpClient.PostAsync(_options.Value.MomoApiUrl, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        Console.WriteLine($"[DEBUG] Momo API Response: {responseContent}");

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Momo API returned an error: {response.StatusCode}");
        }

        var momoResponse = JsonSerializer.Deserialize<MomoCreatePaymentResponseModel>(responseContent);
        return momoResponse;
    }


    public MomoExecuteResponseModel PaymentExecuteAsync(IQueryCollection collection)
    {
        var amount = collection.First(s => s.Key == "amount").Value;
        var orderInfo = collection.First(s => s.Key == "orderInfo").Value;
        var orderId = collection.First(s => s.Key == "orderId").Value;
        var personName = collection.First(s => s.Key == "personName").Value;

        return new MomoExecuteResponseModel()
        {
            Amount = amount,
            OrderId = orderId,
            OrderInfo = orderInfo,
            PersonName = personName
        };
    }

    private string ComputeHmacSha256(string rawData, string secretKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var messageBytes = Encoding.UTF8.GetBytes(rawData);

        using (var hmac = new HMACSHA256(keyBytes))
        {
            return BitConverter.ToString(hmac.ComputeHash(messageBytes)).Replace("-", "").ToLower();
        }
    }
}