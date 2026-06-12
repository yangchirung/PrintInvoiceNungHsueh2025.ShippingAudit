using System.Xml.Serialization;

namespace PrintInvoiceNungHsueh.ShippingAudit.Models
{
    /// <summary>
    /// 自動更新 XML 根節點
    /// </summary>
    [XmlRoot("AutoUpdater")]
    public class SelfUpdateConfig
    {
        /// <summary>
        /// 版本號
        /// </summary>
        [XmlElement("Version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// 檔案清單
        /// </summary>
        [XmlArray("Files")]
        [XmlArrayItem("File")]
        public List<SelfUpdateFile> Files { get; set; } = new();
    }

    /// <summary>
    /// 單一更新檔案
    /// </summary>
    public class SelfUpdateFile
    {
        /// <summary>
        /// 是否下載 (1=是, 0=否)
        /// </summary>
        [XmlAttribute("Download")]
        public string Download { get; set; } = "0";

        /// <summary>
        /// 重新命名的檔名（為空則保持原名）
        /// </summary>
        [XmlAttribute("ReName")]
        public string ReName { get; set; } = string.Empty;

        /// <summary>
        /// 檔案名稱
        /// </summary>
        [XmlText]
        public string FileName { get; set; } = string.Empty;
    }
}