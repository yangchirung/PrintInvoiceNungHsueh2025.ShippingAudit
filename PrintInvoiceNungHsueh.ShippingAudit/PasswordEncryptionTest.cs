using System;
using System.Windows;
using PrintInvoice.BusinessComponent;

namespace PrintInvoiceNungHsueh.ShippingAudit
{
    /// <summary>
    /// 密碼加密功能測試類別
    /// </summary>
    public static class PasswordEncryptionTest
    {
        /// <summary>
        /// 測試密碼加密功能
        /// </summary>
        public static void TestPasswordEncryption()
        {
            try
            {
                // 測試密碼
                string testPassword = "test123";
                
                // 加密密碼
                string hashedPassword = PasswordUtility.HashPassword(testPassword);
                
                // 驗證密碼
                bool isValid = PasswordUtility.VerifyPassword(testPassword, hashedPassword);
                bool isInvalid = PasswordUtility.VerifyPassword("wrongpassword", hashedPassword);
                
                // 顯示測試結果
                string result = $"密碼加密測試結果：\n" +
                               $"原始密碼: {testPassword}\n" +
                               $"加密後: {hashedPassword}\n" +
                               $"正確密碼驗證: {(isValid ? "成功" : "失敗")}\n" +
                               $"錯誤密碼驗證: {(isInvalid ? "失敗" : "成功")}";
                
                MessageBox.Show(result, "密碼加密測試", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"測試過程中發生錯誤：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 