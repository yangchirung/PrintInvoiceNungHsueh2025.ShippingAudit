using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Linq;
using System.Net;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// BPS CM 發票 WebService 服務
    /// 用於與 https://www.bpscm.com.tw/WebService_NPOI2/InvoiceWebServices.asmx 進行通信
    /// </summary>
    public class InvoiceWebService : IInvoiceWebService, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly WebServiceConfiguration _configuration;

        public InvoiceWebService(WebServiceConfiguration configuration = null)
        {
            _configuration = configuration ?? new WebServiceConfiguration();
            _httpClient = CreateHttpClient();
        }

        /// <summary>
        /// 創建 HTTP 客戶端
        /// </summary>
        private HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler();

            // 設定代理伺服器
            if (_configuration.Proxy.IsEnabled)
            {
                handler.Proxy = new WebProxy(_configuration.Proxy.Address, _configuration.Proxy.Port);
                if (!string.IsNullOrEmpty(_configuration.Proxy.Username))
                {
                    handler.Proxy.Credentials = new NetworkCredential(
                        _configuration.Proxy.Username, 
                        _configuration.Proxy.Password);
                }
            }

            // 設定 SSL 驗證
            if (!_configuration.EnableSslValidation)
            {
                handler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;
            }

            var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(_configuration.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("User-Agent", _configuration.UserAgent);

            // 設定認證
            if (_configuration.Authentication.IsEnabled)
            {
                switch (_configuration.Authentication.Type)
                {
                    case AuthenticationType.Basic:
                        var credentials = Convert.ToBase64String(
                            Encoding.ASCII.GetBytes($"{_configuration.Authentication.Username}:{_configuration.Authentication.Password}"));
                        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
                        break;

                    case AuthenticationType.ApiKey:
                        client.DefaultRequestHeaders.Add("X-API-Key", _configuration.Authentication.ApiKey);
                        break;
                }
            }

            return client;
        }

        /// <summary>
        /// 查詢發票資料
        /// </summary>
        public async Task<InvoiceResponse> QueryInvoiceAsync(string invoiceNumber)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                var parameters = new { InvoiceNumber = invoiceNumber };
                var response = await SendSoapRequestAsync("QueryInvoice", parameters);
                
                return new InvoiceResponse
                {
                    Success = true,
                    Message = "查詢成功",
                    Data = response
                };
            });
        }

        /// <summary>
        /// 查詢公司發票資料
        /// </summary>
        public async Task<InvoiceResponse> QueryCompanyInvoicesAsync(string companyId, DateTime startDate, DateTime endDate)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                var parameters = new 
                { 
                    CompanyId = companyId,
                    StartDate = startDate.ToString("yyyy-MM-dd"),
                    EndDate = endDate.ToString("yyyy-MM-dd")
                };
                
                var response = await SendSoapRequestAsync("QueryCompanyInvoices", parameters);
                
                return new InvoiceResponse
                {
                    Success = true,
                    Message = "查詢成功",
                    Data = response
                };
            });
        }

        /// <summary>
        /// 驗證發票號碼
        /// </summary>
        public async Task<InvoiceResponse> ValidateInvoiceAsync(string invoiceNumber)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                var parameters = new { InvoiceNumber = invoiceNumber };
                var response = await SendSoapRequestAsync("ValidateInvoice", parameters);
                
                return new InvoiceResponse
                {
                    Success = true,
                    Message = "驗證成功",
                    Data = response
                };
            });
        }

        /// <summary>
        /// 取得發票統計資料
        /// </summary>
        public async Task<InvoiceResponse> GetInvoiceStatisticsAsync(string companyId, int year, int month)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                var parameters = new 
                { 
                    CompanyId = companyId,
                    Year = year,
                    Month = month
                };
                
                var response = await SendSoapRequestAsync("GetInvoiceStatistics", parameters);
                
                return new InvoiceResponse
                {
                    Success = true,
                    Message = "取得統計資料成功",
                    Data = response
                };
            });
        }

        /// <summary>
        /// 發送自定義 SOAP 請求
        /// </summary>
        public async Task<string> SendCustomRequestAsync(string methodName, object parameters = null)
        {
            return await ExecuteWithRetryAsync(async () =>
            {
                return await SendSoapRequestAsync(methodName, parameters);
            });
        }

        /// <summary>
        /// 執行帶重試的操作
        /// </summary>
        private async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation)
        {
            var lastException = new Exception();
            
            for (int i = 0; i <= _configuration.MaxRetryCount; i++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    
                    if (i < _configuration.MaxRetryCount)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_configuration.RetryIntervalSeconds));
                    }
                }
            }
            
            throw lastException;
        }

        /// <summary>
        /// 發送 SOAP 請求到 WebService
        /// </summary>
        private async Task<string> SendSoapRequestAsync(string methodName, object parameters = null)
        {
            try
            {
                var soapEnvelope = CreateSoapEnvelope(methodName, parameters);
                var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");

                var response = await _httpClient.PostAsync(_configuration.BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                return ExtractSoapResponse(responseContent);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException($"WebService 請求失敗: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new InvalidOperationException($"WebService 請求超時: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 創建 SOAP Envelope
        /// </summary>
        private string CreateSoapEnvelope(string methodName, object parameters)
        {
            var soapNamespace = "http://schemas.xmlsoap.org/soap/envelope/";
            var serviceNamespace = _configuration.ServiceNamespace;

            var envelope = new XElement(XName.Get("Envelope", soapNamespace),
                new XAttribute(XNamespace.Xmlns + "soap", soapNamespace),
                new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
                new XAttribute(XNamespace.Xmlns + "xsd", "http://www.w3.org/2001/XMLSchema"),
                new XElement(XName.Get("Body", soapNamespace),
                    new XElement(XName.Get(methodName, serviceNamespace),
                        parameters != null ? SerializeParameters(parameters) : null
                    )
                )
            );

            return envelope.ToString();
        }

        /// <summary>
        /// 序列化參數
        /// </summary>
        private XElement SerializeParameters(object parameters)
        {
            if (parameters == null) return null;

            var element = new XElement("Parameters");
            var properties = parameters.GetType().GetProperties();

            foreach (var property in properties)
            {
                var value = property.GetValue(parameters);
                if (value != null)
                {
                    element.Add(new XElement(property.Name, value.ToString()));
                }
            }

            return element;
        }

        /// <summary>
        /// 提取 SOAP 回應內容
        /// </summary>
        private string ExtractSoapResponse(string soapResponse)
        {
            try
            {
                var doc = XDocument.Parse(soapResponse);
                var body = doc.Descendants()
                    .FirstOrDefault(x => x.Name.LocalName == "Body");

                if (body != null)
                {
                    // 移除 SOAP 包裝，只返回實際內容
                    var content = body.Elements().FirstOrDefault();
                    return content?.Value ?? soapResponse;
                }

                return soapResponse;
            }
            catch
            {
                // 如果解析失敗，返回原始回應
                return soapResponse;
            }
        }

        /// <summary>
        /// 釋放資源
        /// </summary>
        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    /// <summary>
    /// 發票查詢參數
    /// </summary>
    public class InvoiceQueryParameters
    {
        public string InvoiceNumber { get; set; }
        public string CompanyId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// 發票回應資料
    /// </summary>
    public class InvoiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public object Data { get; set; }
    }
}
