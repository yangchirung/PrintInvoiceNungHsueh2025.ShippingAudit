using PrintInvoice.DataAccess;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintInvoice.BusinessComponent.Services
{
    public class PosInvoiceDetailService
    {
        private readonly ShippingAuditContext _context;

        public PosInvoiceDetailService()
        {
            _context = new ShippingAuditContext();
        }
    }
}
