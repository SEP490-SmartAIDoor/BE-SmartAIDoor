using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;

namespace BusinessLogicLayer.Libraries;

public class VnPayLibrary
{
    private readonly SortedList<string, string> _requestData = new SortedList<string, string>(new VnPayCompare());
    private readonly SortedList<string, string> _responseData = new SortedList<string, string>(new VnPayCompare());

    public PaymentResponse GetFullResponseData(IQueryCollection collection, string hashSecret)
    {
        var vnPay = new VnPayLibrary();
        foreach (var (key, value) in collection)
        {
            if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
            {
                vnPay.AddResponseData(key, value);
            }
        }

        var orderId = vnPay.GetResponseData("vnp_TxnRef");
        var vnPayTranId = Convert.ToInt64(vnPay.GetResponseData("vnp_TransactionNo"));
        var vnpResponseCode = vnPay.GetResponseData("vnp_ResponseCode");
        var vnpSecureHash = collection.FirstOrDefault(k => k.Key == "vnp_SecureHash").Value;
        var orderInfo = vnPay.GetResponseData("vnp_OrderInfo");

        // ✅ Lấy `vnp_Amount` (VNPay gửi số tiền dưới đơn vị `VND * 100`)
        var amountString = vnPay.GetResponseData("vnp_Amount");
        var amount = double.TryParse(amountString, out var parsedAmount) ? parsedAmount / 100 : 0;


        var checkSignature = vnPay.ValidateSignature(vnpSecureHash, hashSecret);
        if (!checkSignature)
        {
            return new PaymentResponse()
            {
                Success = false
            };
        }

        return new PaymentResponse()
        {
            Success = true,
            PaymentMethod = "VnPay",
            OrderDescription = orderInfo,
            OrderId = orderId,
            PaymentId = vnPayTranId.ToString(),
            TransactionId = vnPayTranId.ToString(),
            Token = vnpSecureHash,
            VnPayResponseCode = vnpResponseCode,
            Amount = amount
        };
    }

    public string GetIpAddress(HttpContext context)
    {
        var ipAddress = string.Empty;
        try
        {
            var remoteIpAddress = context.Connection.RemoteIpAddress;

            if (remoteIpAddress != null)
            {
                if (remoteIpAddress.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    remoteIpAddress = Dns.GetHostEntry(remoteIpAddress).AddressList
                        .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork);
                }

                if (remoteIpAddress != null) ipAddress = remoteIpAddress.ToString();

                return ipAddress;
            }
        }
        catch (Exception ex)
        {
            return ex.Message;
        }

        return "127.0.0.1";
    }

    public void AddRequestData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _requestData.Add(key, value);
        }
    }

    public void AddResponseData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _responseData.Add(key, value);
        }
    }

    public string GetResponseData(string key)
    {
        return _responseData.TryGetValue(key, out var retValue) ? retValue : string.Empty;
    }

    public string CreateRequestUrl(string baseUrl)
    {
        var data = new StringBuilder();

        foreach (var (key, value) in _requestData.Where(kv => !string.IsNullOrEmpty(kv.Value)))
        {
            data.Append(WebUtility.UrlEncode(key) + "=" + WebUtility.UrlEncode(value) + "&");
        }

        var querystring = data.ToString();

        // ❌ Không tự động thêm chữ ký tại đây
        if (querystring.Length > 0)
        {
            querystring = querystring.Remove(querystring.Length - 1, 1); // Xóa dấu `&` cuối
        }

        return $"{baseUrl}?{querystring}";
    }


    public bool ValidateSignature(string inputHash, string secretKey)
    {
        var rspRaw = GetResponseData();
        var myChecksum = HmacSha512(secretKey, rspRaw);
        return myChecksum.Equals(inputHash, StringComparison.InvariantCultureIgnoreCase);
    }

    public static string HmacSha512(string key, string inputData)
    {
        var hash = new StringBuilder();
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var inputBytes = Encoding.UTF8.GetBytes(inputData);
        using (var hmac = new HMACSHA512(keyBytes))
        {
            var hashValue = hmac.ComputeHash(inputBytes);
            foreach (var theByte in hashValue)
            {
                hash.Append(theByte.ToString("x2"));
            }
        }

        Console.WriteLine($"[DEBUG] HMAC Input Data: {inputData}");
        Console.WriteLine($"[DEBUG] HMAC Key: {key}");
        Console.WriteLine($"[DEBUG] HMAC Hash: {hash.ToString()}");

        return hash.ToString();
    }

    public string GetResponseData()
    {
        var data = new StringBuilder();
        if (_responseData.ContainsKey("vnp_SecureHashType"))
        {
            _responseData.Remove("vnp_SecureHashType");
        }

        if (_responseData.ContainsKey("vnp_SecureHash"))
        {
            _responseData.Remove("vnp_SecureHash");
        }

        foreach (var (key, value) in _responseData.Where(kv => !string.IsNullOrEmpty(kv.Value)))
        {
            data.Append(WebUtility.UrlEncode(key) + "=" + WebUtility.UrlEncode(value) + "&");
        }

        //remove last '&'
        if (data.Length > 0)
        {
            data.Remove(data.Length - 1, 1);
        }

        return data.ToString();
    }

    public string GetSortedQueryString()
    {
        var data = new StringBuilder();

        foreach (var (key, value) in _requestData)
        {
            if (!string.IsNullOrEmpty(value)) // Bỏ qua các giá trị null hoặc rỗng
            {
                data.Append(WebUtility.UrlEncode(key) + "=" + WebUtility.UrlEncode(value) + "&");
            }
        }

        // ❌ Không lấy `vnp_SecureHash` & `vnp_SecureHashType` khi tạo chữ ký
        if (_requestData.ContainsKey("vnp_SecureHash"))
            _requestData.Remove("vnp_SecureHash");

        if (_requestData.ContainsKey("vnp_SecureHashType"))
            _requestData.Remove("vnp_SecureHashType");

        // 🔹 Xóa ký tự `&` cuối cùng nếu có
        if (data.Length > 0)
            data.Remove(data.Length - 1, 1);

        return data.ToString(); // ✅ Trả về query string đúng chuẩn
    }
}

public class VnPayCompare : IComparer<string>
{
    public int Compare(string x, string y)
    {
        if (x == y) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        var vnpCompare = CompareInfo.GetCompareInfo("en-US");
        return vnpCompare.Compare(x, y, CompareOptions.Ordinal);
    }
}