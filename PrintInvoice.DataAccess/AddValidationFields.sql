-- 新增檢核狀態和錯誤訊息欄位到 OrderDetail 表格
-- 執行前請先備份資料庫

-- 檢查欄位是否已存在，如果不存在則新增
DO $$
BEGIN
    -- 新增 ValidationStatus 欄位
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'OrderDetail' AND column_name = 'ValidationStatus'
    ) THEN
        ALTER TABLE "OrderDetail" ADD COLUMN "ValidationStatus" VARCHAR(20);
    END IF;
    
    -- 新增 ValidationError 欄位
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'OrderDetail' AND column_name = 'ValidationError'
    ) THEN
        ALTER TABLE "OrderDetail" ADD COLUMN "ValidationError" VARCHAR(500);
    END IF;
    
    RAISE NOTICE 'Validation fields added successfully';
END $$;
