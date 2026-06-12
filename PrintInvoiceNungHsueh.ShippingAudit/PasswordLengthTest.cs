using System;
using System.Windows;
using PrintInvoice.BusinessComponent;

namespace PrintInvoiceNungHsueh.ShippingAudit
{
    /// <summary>
    /// 密碼長度測試類別
    /// </summary>
    public static class PasswordLengthTest
    {
        /// <summary>
        /// 測試密碼雜湊值長度
        /// </summary>
        public static void TestPasswordLength()
        {
            try
            {
                // 測試不同長度的密碼
                string[] testPasswords = {
                    "a",
                    "test123",
                    "MyPassword123!",
                    "VeryLongPasswordWithSpecialCharacters@#$%^&*()_+{}|:<>?[]\\;'\",./",
                    ""
                };

                string result = "SHA256 雜湊值長度測試結果：\n\n";

                foreach (string password in testPasswords)
                {
                    string hashedPassword = PasswordUtility.HashPassword(password);
                    result += $"原始密碼: \"{password}\"\n";
                    result += $"密碼長度: {password.Length}\n";
                    result += $"雜湊值: {hashedPassword}\n";
                    result += $"雜湊值長度: {hashedPassword.Length}\n";
                    result += "---\n";
                }

                // 測試驗證功能
                string testPassword = "test123";
                string hashedTestPassword = PasswordUtility.HashPassword(testPassword);
                bool isValid = PasswordUtility.VerifyPassword(testPassword, hashedTestPassword);
                bool isInvalid = PasswordUtility.VerifyPassword("wrong", hashedTestPassword);

                result += $"\n驗證測試:\n";
                result += $"正確密碼驗證: {(isValid ? "成功" : "失敗")}\n";
                result += $"錯誤密碼驗證: {(isInvalid ? "失敗" : "成功")}\n";

                MessageBox.Show(result, "密碼長度測試", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"測試過程中發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 