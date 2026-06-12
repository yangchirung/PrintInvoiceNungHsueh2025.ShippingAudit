using System.Configuration;
using System.IO;
using System.Net.Http;
using System.Xml.Serialization;
using PrintInvoice.WpfDownload.Models;

namespace PrintInvoice.WpfDownload.Services;

public class UpdateDownloadService
{
    private readonly string _basePath;
    private readonly string _serverUri;
    private readonly string _serverUpdateFile;
    private readonly string _clientUpdateFile;
    private readonly string _tmpFolder;
    private readonly HttpClient _httpClient = new();

    public UpdateDownloadService()
    {
        _basePath = AppDomain.CurrentDomain.BaseDirectory;
        _serverUri = (ConfigurationManager.AppSettings["ServerUri"] ?? "").TrimEnd('/') + "/";
        _serverUpdateFile = ConfigurationManager.AppSettings["ServerUpdateFile"] ?? "ServerUpdateList.xml";
        _clientUpdateFile = ConfigurationManager.AppSettings["ClientUpdateFile"] ?? "ClientUpdateList.xml";
        _tmpFolder = ConfigurationManager.AppSettings["TmpFolder"] ?? "tmpDownload";
    }

    /// <summary>
    /// 下載 ServerUpdateList.xml 並與 Client 比對，回傳需更新的檔案清單；若無需更新回傳空清單。
    /// </summary>
    public async Task<List<UpdateFileItem>> GetFilesToUpdateAsync(CancellationToken cancellationToken = default)
    {
        var serverListPath = Path.Combine(_basePath, _tmpFolder, _serverUpdateFile);
        var clientListPath = Path.Combine(_basePath, _clientUpdateFile);

        // 確保暫存目錄存在
        var tmpDir = Path.Combine(_basePath, _tmpFolder);
        Directory.CreateDirectory(tmpDir);

        // 1. 下載 ServerUpdateList.xml 到 tmp 目錄
        var serverListUrl = _serverUri + _serverUpdateFile;
        try
        {
            var bytes = await _httpClient.GetByteArrayAsync(serverListUrl, cancellationToken);
            await File.WriteAllBytesAsync(serverListPath, bytes, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"無法下載更新清單: {serverListUrl}", ex);
        }

        var server = LoadAutoUpdater(serverListPath);
        if (server?.Files == null || server.Files.Count == 0)
            return new List<UpdateFileItem>();

        var serverItems = server.Files.Select(f => f.ToUpdateFileItem()).ToList();

        // 1.1 沒有 ClientUpdateList.xml → 全部都要更新
        if (!File.Exists(clientListPath))
            return serverItems;

        // 1.2 有 ClientUpdateList.xml → 比對 Download 值，不同才要更新
        var client = LoadAutoUpdater(clientListPath);
        var clientByFileName = (client?.Files ?? new List<UpdateFileItemXml>())
            .Select(f => f.ToUpdateFileItem())
            .ToDictionary(x => x.FileName, StringComparer.OrdinalIgnoreCase);

        var toUpdate = new List<UpdateFileItem>();
        foreach (var item in serverItems)
        {
            if (!clientByFileName.TryGetValue(item.FileName, out var clientItem))
            {
                toUpdate.Add(item);
                continue;
            }
            if (!string.Equals(item.Download, clientItem.Download, StringComparison.OrdinalIgnoreCase))
                toUpdate.Add(item);
        }

        return toUpdate;
    }

    /// <summary>
    /// 下載需更新的檔案到暫存目錄(tmpDownload)，全部下載成功後，再複製到執行目錄相對路徑，
    /// 最後將 ServerUpdateList 更名為 ClientUpdateList。
    /// </summary>
    public async Task DownloadAndApplyUpdatesAsync(
        List<UpdateFileItem> filesToUpdate,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var total = filesToUpdate.Count;
        var tmpBaseDir = Path.Combine(_basePath, _tmpFolder);
        Directory.CreateDirectory(tmpBaseDir);

        // 第一階段：全部檔案先下載到 tmpDownload 目錄底下
        for (var i = 0; i < filesToUpdate.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = filesToUpdate[i];
            progress?.Report(new DownloadProgress(i + 1, total, item.FileName));

            var tmpDir = string.IsNullOrWhiteSpace(item.Folder)
                ? tmpBaseDir
                : Path.Combine(tmpBaseDir, item.Folder);
            Directory.CreateDirectory(tmpDir);

            var downloadUrl = _serverUri + item.FileName;
            var tmpPath = Path.Combine(tmpDir, item.TargetFileName);

            try
            {
                // 以串流方式下載到暫存檔案，並回報較細緻的進度（依檔案大小）
                using var response = await _httpClient.GetAsync(
                    downloadUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
                response.EnsureSuccessStatusCode();

                var contentLength = response.Content.Headers.ContentLength;
                await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using var fileStream = new FileStream(
                    tmpPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true);

                var buffer = new byte[81920];
                long totalBytesRead = 0;
                int bytesRead;

                while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                {
                    await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                    totalBytesRead += bytesRead;

                    if (contentLength.HasValue && contentLength.Value > 0)
                    {
                        // 依「所有檔案的整體進度」計算百分比（以下載階段為主）
                        var fileFraction = (double)totalBytesRead / contentLength.Value;
                        var overallFraction = (double)i / total + fileFraction / total;
                        var percent = overallFraction * 100;
                        progress?.Report(new DownloadProgress(i + 1, total, item.FileName, percent));
                    }
                }
            }
            catch (Exception ex)
            {
                // 若任何檔案下載失敗，就直接丟出例外，不進行後續複製
                throw new InvalidOperationException($"下載失敗: {item.FileName} from {downloadUrl}", ex);
            }
        }

        // 第二階段：所有檔案下載成功後，才從 tmpDownload 複製到執行目錄（與 PrintInvoice.WpfDownload.exe 相同目錄底下）
        for (var i = 0; i < filesToUpdate.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = filesToUpdate[i];

            var tmpDir = string.IsNullOrWhiteSpace(item.Folder)
                ? tmpBaseDir
                : Path.Combine(tmpBaseDir, item.Folder);
            var tmpPath = Path.Combine(tmpDir, item.TargetFileName);

            if (!File.Exists(tmpPath))
                throw new FileNotFoundException($"暫存檔不存在: {tmpPath}");

            var targetDir = string.IsNullOrWhiteSpace(item.Folder)
                ? _basePath
                : Path.Combine(_basePath, item.Folder);
            Directory.CreateDirectory(targetDir);

            var targetPath = Path.Combine(targetDir, item.TargetFileName);

            // 覆寫目標檔案，相當於「複製貼上」到 PrintInvoice.WpfDownload.exe 相同的目錄底下
            File.Copy(tmpPath, targetPath, overwrite: true);
        }

        // 1.4 將 ServerUpdateList.xml 更名為 ClientUpdateList.xml
        var serverListPath = Path.Combine(_basePath, _tmpFolder, _serverUpdateFile);
        var clientListPath = Path.Combine(_basePath, _clientUpdateFile);
        if (File.Exists(serverListPath))
        {
            if (File.Exists(clientListPath))
                File.Delete(clientListPath);
            File.Move(serverListPath, clientListPath,true);
        }

        progress?.Report(new DownloadProgress(total, total, "完成"));
    }

    public static AutoUpdater? LoadAutoUpdater(string xmlPath)
    {
        if (!File.Exists(xmlPath)) return null;
        var xml = File.ReadAllText(xmlPath);
        var serializer = new XmlSerializer(typeof(AutoUpdater));
        using var reader = new StringReader(xml);
        return (AutoUpdater?)serializer.Deserialize(reader);
    }

    public static string GetClientExecute()
    {
        return ConfigurationManager.AppSettings["ClientExecute"] ?? "PrintInvoice.exe";
    }
}

public class DownloadProgress
{
    public int Current { get; }
    public int Total { get; }
    public string CurrentFileName { get; }
        public double Percent { get; }

    public DownloadProgress(int current, int total, string currentFileName)
    {
        Current = current;
        Total = total;
        CurrentFileName = currentFileName;
            Percent = Total > 0 ? (double)Current / Total * 100 : 0;
    }

        public DownloadProgress(int current, int total, string currentFileName, double percent)
        {
            Current = current;
            Total = total;
            CurrentFileName = currentFileName;
            Percent = percent;
        }
}
