# 密碼加密功能說明

## 概述
本專案已新增密碼加密功能，使用 SHA256 演算法對密碼進行不可逆加密，提升系統安全性。

## 新增功能

### 1. PasswordUtility 類別（位於 PrintInvoice.BusinessComponent）

#### HashPassword(string password)
- **功能**: 使用 SHA256 對密碼進行不可逆加密
- **參數**: 
  - `password`: 要加密的密碼字串
- **回傳值**: 加密後的密碼雜湊值（64位元十六進位字串）
- **使用範例**:
```csharp
string hashedPassword = PasswordUtility.HashPassword("myPassword123");
```

#### VerifyPassword(string password, string hashedPassword)
- **功能**: 驗證密碼是否與加密後的雜湊值相符
- **參數**:
  - `password`: 要驗證的密碼
  - `hashedPassword`: 加密後的密碼雜湊值
- **回傳值**: 如果密碼相符則返回 true，否則返回 false
- **使用範例**:
```csharp
bool isValid = PasswordUtility.VerifyPassword("myPassword123", hashedPassword);
```

### 2. UserAccountService 更新

已更新以下方法以使用新的密碼加密功能：

- `ValidateUserCredentialsAsync()`: 使用加密方法驗證使用者登入
- `ChangePasswordAsync()`: 使用加密方法處理密碼變更
- `UpdatePaswdAsync()`: 使用加密方法設定預設密碼

### 3. 登入頁面更新

登入頁面 (`login.xaml.cs`) 已更新為使用新的密碼驗證方法，確保與加密功能相容。

### 4. 密碼遷移工具

#### PasswordMigrationUtility 類別
- **MigratePasswordsAsync()**: 將現有明文密碼遷移為加密密碼
- **NeedsMigrationAsync()**: 檢查是否需要進行密碼遷移

## 安全性特點

1. **不可逆加密**: 使用 SHA256 演算法，無法從雜湊值反推原始密碼
2. **一致性**: 相同密碼每次加密都會產生相同的雜湊值
3. **錯誤處理**: 包含完整的例外處理機制
4. **大小寫不敏感**: 雜湊值比較時不區分大小寫

## 資料庫變更

### 密碼欄位長度變更
- **原長度**: `varchar(20)`
- **新長度**: `varchar(64)`
- **原因**: SHA256 雜湊值固定為 64 個字元

### 資料庫更新腳本
執行以下 SQL 腳本來更新資料庫結構：

```sql
-- PostgreSQL 語法
ALTER TABLE "UserAccount" ALTER COLUMN "Paswd" TYPE VARCHAR(64);

-- SQL Server 語法
-- ALTER TABLE UserAccount ALTER COLUMN Paswd VARCHAR(64) NOT NULL;
```

## 部署步驟

### 1. 資料庫更新
1. 備份現有資料庫
2. 執行資料庫更新腳本
3. 確認 `UserAccount` 表的 `Paswd` 欄位已更新為 `varchar(64)`

### 2. 密碼遷移
如果資料庫中已有明文密碼，需要進行遷移：

```csharp
// 檢查是否需要遷移
bool needsMigration = await PasswordMigrationUtility.NeedsMigrationAsync();

if (needsMigration)
{
    // 執行密碼遷移
    string result = await PasswordMigrationUtility.MigratePasswordsAsync();
    Console.WriteLine(result);
}
```

### 3. 應用程式更新
1. 部署新的應用程式版本
2. 重新啟動應用程式
3. 測試登入功能

## 測試功能

專案中包含 `PasswordEncryptionTest` 類別，可用於測試密碼加密功能：

```csharp
PasswordEncryptionTest.TestPasswordEncryption();
```

## 注意事項

1. **資料庫備份**: 執行任何資料庫變更前務必先備份
2. **密碼長度**: 加密後的雜湊值固定為 64 個字元
3. **向後相容性**: 遷移工具會自動跳過已加密的密碼
4. **測試環境**: 建議先在測試環境中驗證所有功能

## 使用建議

1. 在新增使用者時，使用 `PasswordUtility.HashPassword()` 加密密碼
2. 在驗證密碼時，使用 `PasswordUtility.VerifyPassword()` 進行驗證
3. 定期更新密碼以提升安全性
4. 考慮在未來版本中加入 Salt 機制以進一步提升安全性

## 故障排除

### 常見問題

1. **密碼欄位長度錯誤**
   - 確保已執行資料庫更新腳本
   - 檢查 `UserAccount` 模型中的 `StringLength` 屬性

2. **密碼驗證失敗**
   - 檢查是否已執行密碼遷移
   - 確認新舊密碼格式是否正確

3. **編譯錯誤**
   - 確保所有專案都已重新編譯
   - 檢查專案參考是否正確 