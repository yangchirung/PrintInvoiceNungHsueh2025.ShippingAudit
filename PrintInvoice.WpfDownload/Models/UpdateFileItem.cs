namespace PrintInvoice.WpfDownload.Models;

/// <summary>
/// 單一更新檔案項目 (對應 XML 中的 File 節點)
/// </summary>
public class UpdateFileItem
{
    /// <summary>是否需下載：依 Download 版本與 Client 比對</summary>
    public string Download { get; set; } = string.Empty;

    /// <summary>空值=同目錄，非空=子目錄路徑</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>下載後是否重新命名；有值則下載後改為此檔名</summary>
    public string ReName { get; set; } = string.Empty;

    /// <summary>檔案名稱 (來源檔名，或 ReName 為空時的最終檔名)</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>下載後實際要存成的檔名：ReName 有值用 ReName，否則用 FileName</summary>
    public string TargetFileName => string.IsNullOrWhiteSpace(ReName) ? FileName : ReName;
}
