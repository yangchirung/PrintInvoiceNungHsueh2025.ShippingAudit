-- 更新 UserAccount 表的 Paswd 欄位長度以支援 SHA256 雜湊值
-- SHA256 雜湊值長度為 64 個字元，設定為 128 以提供緩衝空間

-- PostgreSQL 語法
ALTER TABLE "UserAccount" ALTER COLUMN "Paswd" TYPE VARCHAR(128);

-- 如果使用 SQL Server，請使用以下語法：
-- ALTER TABLE UserAccount ALTER COLUMN Paswd VARCHAR(128) NOT NULL;

-- 注意事項：
-- 1. 執行此腳本前請先備份資料庫
-- 2. 如果資料庫中已有資料，建議先將現有密碼加密後再執行此腳本
-- 3. 執行後需要重新啟動應用程式以使用新的密碼加密功能
-- 4. SHA256 雜湊值固定為 64 個字元，設定 128 字元是為了未來擴展性 