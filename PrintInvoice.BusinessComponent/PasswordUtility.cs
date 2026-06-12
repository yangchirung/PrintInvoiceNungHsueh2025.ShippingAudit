using System;
using System.Security.Cryptography;
using System.Text;

namespace PrintInvoice.BusinessComponent
{
    /// <summary>
    /// 密碼加密工具類別
    /// </summary>
    public static class PasswordUtility
    {
        /// <summary>
        /// 使用 SHA256 對密碼進行不可逆加密
        /// </summary>
        /// <param name="password">要加密的密碼</param>
        /// <returns>加密後的密碼雜湊值</returns>
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return string.Empty;

            try
            {
                using (var sha256 = SHA256.Create())
                {
                    // 將密碼轉換為位元組陣列
                    byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
                    
                    // 計算雜湊值
                    byte[] hashBytes = sha256.ComputeHash(passwordBytes);
                    
                    // 將位元組陣列轉換為十六進位字串
                    StringBuilder stringBuilder = new StringBuilder();
                    for (int i = 0; i < hashBytes.Length; i++)
                    {
                        stringBuilder.Append(hashBytes[i].ToString("x2"));
                    }
                    
                    return stringBuilder.ToString();
                }
            }
            catch (Exception)
            {
                // 如果加密過程發生錯誤，返回空字串
                return string.Empty;
            }
        }

        /// <summary>
        /// 驗證密碼是否與加密後的雜湊值相符
        /// </summary>
        /// <param name="password">要驗證的密碼</param>
        /// <param name="hashedPassword">加密後的密碼雜湊值</param>
        /// <returns>如果密碼相符則返回 true，否則返回 false</returns>
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hashedPassword))
                return false;

            // 對輸入的密碼進行加密，然後與儲存的雜湊值比較
            string inputHash = HashPassword(password);
            return inputHash.Equals(hashedPassword, StringComparison.OrdinalIgnoreCase);
        }
    }
} 