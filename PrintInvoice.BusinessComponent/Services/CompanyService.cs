using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{
    public class CompanyService
    {
        private readonly ShippingAuditContext _context;

        public CompanyService()
        {
            _context = new ShippingAuditContext();
        }

        /// <summary>
        /// 查詢指定賣方統一編號的公司資料（同步版本）
        /// </summary>
        /// <param name="sellerBan">賣方統一編號</param>
        /// <returns>符合條件的公司資料列表</returns>
        public List<Company> GetCompanyBySellerBan()
        {
            string sellerBan = "24228174";
            return _context.Company
                .Where(c => c.SellerBan == sellerBan)
                .ToList();
        }

        /// <summary>
        /// 查詢指定賣方統一編號的公司資料（同步版本）
        /// </summary>
        /// <param name="sellerBan">賣方統一編號</param>
        /// <returns>符合條件的公司資料列表</returns>
        public List<Company> GetCompaniesBySellerBan(string sellerBan)
        {
            return _context.Company
                .Where(c => c.SellerBan == sellerBan)
                .ToList();
        }
    }
}
