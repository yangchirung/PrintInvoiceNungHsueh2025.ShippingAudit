import sys
import json
import logging
import os
import warnings
from paddleocr import PaddleOCR

def suppress_all_output():
    """完全抑制所有不必要的輸出"""
    # 關閉所有日誌
    logging.getLogger('ppocr').setLevel(logging.CRITICAL)
    logging.getLogger('paddle').setLevel(logging.CRITICAL)
    logging.getLogger('paddleocr').setLevel(logging.CRITICAL)
    
    # 關閉警告
    warnings.filterwarnings('ignore')
    
    # 設置環境變量
    os.environ['GLOG_v'] = '0'
    os.environ['GLOG_logtostderr'] = '0'
    os.environ['PADDLE_LOG_LEVEL'] = '0'

def main():
    if len(sys.argv) < 2:
        print(json.dumps({"error": "請提供圖片路徑"}))
        return

    # 抑制所有輸出
    suppress_all_output()
    
    image_path = sys.argv[1]
    
    try:
        # 初始化 OCR，使用最簡潔的配置
        ocr = PaddleOCR(
            use_angle_cls=True, 
            lang='ch', 
            show_log=False,
            use_gpu=False,
            enable_mkldnn=False,  # 關閉 MKLDNN 可以減少輸出
            use_pdserving=False   # 關閉 PD Serving
        )
        
        # 執行 OCR 識別
        result = ocr.ocr(image_path, cls=True)
        
        # 處理結果
        if result and result[0]:
            texts = []
            for line in result[0]:
                if line and len(line) >= 2 and line[1]:
                    txt, confidence = line[1][0], line[1][1]
                    texts.append({"text": txt, "score": float(confidence)})
            
            print(json.dumps(texts, ensure_ascii=False))
        else:
            print(json.dumps([], ensure_ascii=False))
            
    except Exception as e:
        print(json.dumps({"error": f"OCR 處理失敗: {str(e)}"}))

if __name__ == "__main__":
    main()
