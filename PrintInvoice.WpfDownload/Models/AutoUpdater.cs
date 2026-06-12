using System.Xml.Serialization;

namespace PrintInvoice.WpfDownload.Models;

/// <summary>
/// 對應 ServerUpdateList.xml / ClientUpdateList.xml 根節點 AutoUpdater
/// </summary>
[XmlRoot("AutoUpdater")]
public class AutoUpdater
{
    [XmlElement("Version")]
    public string Version { get; set; } = string.Empty;

    [XmlArray("Files")]
    [XmlArrayItem("File")]
    public List<UpdateFileItemXml> Files { get; set; } = new();
}

/// <summary>
/// XML 中 File 節點 (屬性 Download, Folder, ReName，內文為檔名)
/// </summary>
public class UpdateFileItemXml
{
    [XmlAttribute("Download")]
    public string Download { get; set; } = string.Empty;

    [XmlAttribute("Folder")]
    public string Folder { get; set; } = string.Empty;

    [XmlAttribute("ReName")]
    public string ReName { get; set; } = string.Empty;

    [XmlText]
    public string FileName { get; set; } = string.Empty;

    public UpdateFileItem ToUpdateFileItem() => new()
    {
        Download = Download,
        Folder = Folder?.Trim() ?? string.Empty,
        ReName = ReName?.Trim() ?? string.Empty,
        FileName = FileName?.Trim() ?? string.Empty
    };
}
