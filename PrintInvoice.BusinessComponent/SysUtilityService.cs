using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using PrintInvoice.Core;
using Microsoft.EntityFrameworkCore;

namespace PrintInvoice.BusinessComponent
{
    public class SysUtilityService
    {
        //public static string GetSplitFtpFilePath()
        //{
        //    using (var context = new ShippingAuditContext())
        //    {
        //        var utility = context.SysUtilitys
        //            .FirstOrDefault(u => u.ItemType == "FilePath" && u.ItemNo == "SplitFtpFile");

        //        return utility?.Value1 ?? string.Empty;
        //    }
        //}

        public static IEnumerable<SysUtilitys> GetFilePath(string itemType)
        {
            using (var context = new ShippingAuditContext())
            {
                var utilities = context.SysUtilitys
                    .AsNoTracking()
                    .Where(u => u.ItemType == itemType)
                    .ToList();

                return utilities;
            }
        }
    }
}
