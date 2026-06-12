using PrintInvoice.DataAccess.Models;

namespace PrintInvoiceNungHsueh.ShippingAudit.Utils
{
    public static class CurrentUser
    {
        public static string Account { get; set; }
        public static string AccountName { get; set; }
        public static string AccountType { get; set; }

        public static string UserName => Account;

        public static void SetUserInfo(UserAccount user)
        {
            Account = user.Account;
            AccountName = user.AccountName;
            AccountType = user.AccountType;
        }

        public static void Clear()
        {
            Account = null;
            AccountName = null;
            AccountType = null;
        }
    }
}