using System;
using System.Threading.Tasks;

namespace PrintInvoice.BusinessComponent.Services
{
    /// <summary>
    /// 發票 WebService 介面
    /// </summary>
    public interface IInvoiceWebService
    {
        /// <summary>
        /// 查詢發票資料
        /// </summary>
        /// <param name="invoiceNumber">發票號碼</param>
        /// <returns>發票資料</returns>
        Task<InvoiceResponse> QueryInvoiceAsync(string invoiceNumber);

        /// <summary>
        /// 查詢公司發票資料
        /// </summary>
        /// <param name="companyId">公司ID</param>
        /// <param name="startDate">開始日期</param>
        /// <param name="endDate">結束日期</param>
        /// <returns>發票資料列表</returns>
        Task<InvoiceResponse> QueryCompanyInvoicesAsync(string companyId, DateTime startDate, DateTime endDate);

        /// <summary>
        /// 驗證發票號碼
        /// </summary>
        /// <param name="invoiceNumber">發票號碼</param>
        /// <returns>驗證結果</returns>
        Task<InvoiceResponse> ValidateInvoiceAsync(string invoiceNumber);

        /// <summary>
        /// 取得發票統計資料
        /// </summary>
        /// <param name="companyId">公司ID</param>
        /// <param name="year">年度</param>
        /// <param name="month">月份</param>
        /// <returns>統計資料</returns>
        Task<InvoiceResponse> GetInvoiceStatisticsAsync(string companyId, int year, int month);

        /// <summary>
        /// 發送自定義 SOAP 請求
        /// </summary>
        /// <param name="methodName">方法名稱</param>
        /// <param name="parameters">參數</param>
        /// <returns>回應內容</returns>
        Task<string> SendCustomRequestAsync(string methodName, object parameters = null);
    }
}
