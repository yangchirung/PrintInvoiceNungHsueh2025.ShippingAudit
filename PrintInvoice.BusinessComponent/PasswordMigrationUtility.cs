using System;
using System.Threading.Tasks;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace PrintInvoice.BusinessComponent
{
    /// <summary>
    /// 密碼遷移工具類別
    /// 用於將現有的明文密碼轉換為加密密碼
    /// </summary>
    public static class PasswordMigrationUtility
    {
        /// <summary>
        /// 遷移所有現有的明文密碼為加密密碼
        /// </summary>
        /// <returns>遷移結果訊息</returns>
        public static async Task<string> MigratePasswordsAsync()
        {
            try
            {
                using (var context = new ShippingAuditContext())
                {
                    var users = await context.UserAccount.ToListAsync();
                    int migratedCount = 0;
                    int skippedCount = 0;

                    foreach (var user in users)
                    {
                        // 檢查密碼是否已經是加密格式（64字元長度，SHA256標準）
                        if (user.Paswd.Length == 64 && IsHexString(user.Paswd))
                        {
                            // 已經是加密密碼，跳過
                            skippedCount++;
                            continue;
                        }

                        // 將明文密碼加密
                        string originalPassword = user.Paswd;
                        user.Paswd = PasswordUtility.HashPassword(originalPassword);
                        migratedCount++;
                    }

                    if (migratedCount > 0)
                    {
                        await context.SaveChangesAsync();
                    }

                    return $"密碼遷移完成！\n已遷移: {migratedCount} 個帳號\n已跳過: {skippedCount} 個帳號";
                }
            }
            catch (Exception ex)
            {
                return $"密碼遷移失敗：{ex.Message}";
            }
        }

        /// <summary>
        /// 檢查字串是否為十六進位格式
        /// </summary>
        /// <param name="str">要檢查的字串</param>
        /// <returns>如果是十六進位格式則返回 true</returns>
        private static bool IsHexString(string str)
        {
            if (string.IsNullOrEmpty(str))
                return false;

            foreach (char c in str)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 檢查是否需要進行密碼遷移
        /// </summary>
        /// <returns>如果有明文密碼需要遷移則返回 true</returns>
        public static async Task<bool> NeedsMigrationAsync()
        {
            try
            {
                using (var context = new ShippingAuditContext())
                {
                    var users = await context.UserAccount.ToListAsync();
                    
                    foreach (var user in users)
                    {
                        // 如果密碼不是64字元長度或不是十六進位格式，則需要遷移
                        if (user.Paswd.Length != 64 || !IsHexString(user.Paswd))
                        {
                            return true;
                        }
                    }
                    
                    return false;
                }
            }
            catch (Exception)
            {
                // 如果發生錯誤，假設需要遷移
                return true;
            }
        }
    }
} 