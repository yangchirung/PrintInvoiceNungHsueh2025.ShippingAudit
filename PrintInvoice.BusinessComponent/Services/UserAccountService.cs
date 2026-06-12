using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrintInvoice.DataAccess;
using PrintInvoice.DataAccess.Models;

namespace PrintInvoice.BusinessComponent.Services
{
    public class UserAccountService
    {
        private readonly ShippingAuditContext _context;

        public UserAccountService()
        {
            _context = new ShippingAuditContext();
        }

        public async Task<List<UserAccount>> GetAllUserAccountsAsync()
        {
            return await _context.UserAccount.ToListAsync();
        }

        public List<UserAccount> GetAllUserAccounts()
        {
            return _context.UserAccount.ToList();
        }

        public async Task<UserAccount> GetUserAccountByIdAsync(int id)
        {
            return await _context.UserAccount.FindAsync(id);
        }

        public async Task<UserAccount> GetUserAccountByAccountAsync(string account)
        {
            return await _context.UserAccount.FirstOrDefaultAsync(u => u.Account == account);
        }

        public async Task<UserAccount> AddUserAccountAsync(UserAccount userAccount)
        {
            // 在寫入資料庫之前先對密碼進行加密
            if (!string.IsNullOrEmpty(userAccount.Paswd))
            {
                userAccount.Paswd = PasswordUtility.HashPassword(userAccount.Paswd);
            }
            
            userAccount.CreatedTime = DateTime.Now;
            _context.UserAccount.Add(userAccount);
            await _context.SaveChangesAsync();
            return userAccount;
        }

        public async Task<UserAccount> UpdateUserAccountAsync(UserAccount userAccount)
        {
            var existingUser = await _context.UserAccount.FindAsync(userAccount.Id);
            if (existingUser == null)
                return null;

            existingUser.Account = userAccount.Account;
            existingUser.AccountName = userAccount.AccountName;
            existingUser.IsEnabled = userAccount.IsEnabled;
            existingUser.Memo = userAccount.Memo;
            existingUser.UpdatedBy = userAccount.UpdatedBy;
            existingUser.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return existingUser;
        }

        public async Task<bool> DisableUserAccountAsync(int id, string updatedBy)
        {
            var user = await _context.UserAccount.FindAsync(id);
            if (user == null)
                return false;

            user.IsEnabled = false;
            user.UpdatedBy = updatedBy;
            user.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EnableUserAccountAsync(int id, string updatedBy)
        {
            var user = await _context.UserAccount.FindAsync(id);
            if (user == null)
                return false;

            user.IsEnabled = true;
            user.UpdatedBy = updatedBy;
            user.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<UserAccountViewModel>> QueryUserAccountByFilterAsync(
            string account = null,
            string accountName = null,
            string accountType = null,
            bool? isEnabled = null)
        {
            IQueryable<UserAccount> query = _context.UserAccount;

            if (!string.IsNullOrWhiteSpace(account))
            {
                query = query.Where(u => u.Account.Contains(account));
            }

            if (!string.IsNullOrWhiteSpace(accountName))
            {
                query = query.Where(u => u.AccountName.Contains(accountName));
            }

            if (!string.IsNullOrWhiteSpace(accountType))
            {
                query = query.Where(u => u.AccountType.Contains(accountType));
            }

            if (isEnabled.HasValue)
            {
                query = query.Where(u => u.IsEnabled == isEnabled.Value);
            }

            var userAccounts = await query.ToListAsync();
            
            // 轉換為 UserAccountViewModel 並添加 AccountTypeName
            return userAccounts.Select(u => UserAccountViewModel.FromUserAccount(u)).ToList();
        }

        public async Task<bool> UpdatePaswdAsync(string account, string updatedBy)
        {
            var user = await GetUserAccountByAccountAsync(account);
            if (user == null)
                return false;

            // 使用加密後的帳號作為預設密碼
            user.Paswd = PasswordUtility.HashPassword(user.Account);
            user.UpdatedBy = updatedBy;
            user.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ValidateUserCredentialsAsync(string account, string password)
        {
            var user = await GetUserAccountByAccountAsync(account);
            if (user == null)
                return false;

            // 檢查帳號是否啟用
            if (!user.IsEnabled)
                return false;

            // 使用加密方法驗證密碼
            return PasswordUtility.VerifyPassword(password, user.Paswd);
        }

        public async Task<(bool success, string message)> ChangePasswordAsync(string account, string currentPassword, string newPassword, string confirmPassword)
        {
            // 驗證使用者存在性
            var user = await GetUserAccountByAccountAsync(account);
            if (user == null)
                return (false, "使用者不存在");

            // 驗證帳號是否啟用
            if (!user.IsEnabled)
                return (false, "帳號已停用");

            // 使用加密方法驗證目前密碼
            if (!PasswordUtility.VerifyPassword(currentPassword, user.Paswd))
                return (false, "目前密碼不正確");

            // 驗證新密碼與確認密碼是否相符
            if (newPassword != confirmPassword)
                return (false, "新密碼與確認密碼不相符");

            // 更新密碼（使用加密後的密碼）
            user.Paswd = PasswordUtility.HashPassword(newPassword);
            user.UpdatedTime = DateTime.Now;

            await _context.SaveChangesAsync();
            return (true, "密碼變更成功");
        }
    }
}