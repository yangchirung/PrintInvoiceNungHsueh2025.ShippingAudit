using System;

namespace PrintInvoice.DataAccess.Models
{
    public class UserAccountViewModel
    {
        public int Id { get; set; }
        public string Account { get; set; }
        public string AccountName { get; set; }
        public string AccountType { get; set; }
        public string AccountTypeName { get; set; }
        public string Paswd { get; set; }
        public bool IsEnabled { get; set; }
        public string Memo { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedTime { get; set; }
        public string UpdatedBy { get; set; }
        public DateTime? UpdatedTime { get; set; }

        /// <summary>
        /// 從 UserAccount 實體轉換為 UserAccountViewModel
        /// </summary>
        /// <param name="userAccount">UserAccount 實體</param>
        /// <returns>UserAccountViewModel</returns>
        public static UserAccountViewModel FromUserAccount(UserAccount userAccount)
        {
            if (userAccount == null)
                return null;

            return new UserAccountViewModel
            {
                Id = userAccount.Id,
                Account = userAccount.Account,
                AccountName = userAccount.AccountName,
                AccountType = userAccount.AccountType,
                AccountTypeName = GetAccountTypeName(userAccount.AccountType),
                Paswd = userAccount.Paswd,
                IsEnabled = userAccount.IsEnabled,
                Memo = userAccount.Memo,
                CreatedBy = userAccount.CreatedBy,
                CreatedTime = userAccount.CreatedTime,
                UpdatedBy = userAccount.UpdatedBy,
                UpdatedTime = userAccount.UpdatedTime
            };
        }

        /// <summary>
        /// 根據 AccountType 取得對應的顯示名稱
        /// </summary>
        /// <param name="accountType">帳號類型</param>
        /// <returns>帳號類型顯示名稱</returns>
        private static string GetAccountTypeName(string accountType)
        {
            return accountType switch
            {
                "Admin" => "管理者帳號",
                "User" => "一般帳號",
                _ => accountType
            };
        }
    }
} 