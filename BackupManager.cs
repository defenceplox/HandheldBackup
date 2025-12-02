using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;

public class BackupManager
{
    private string destination;
    private string logPath;
    public BackupLog Log { get; private set; } = new();

    public BackupManager(string destination)
    {
        SetDestination(destination);
    }

    public string GetDestination() => destination;

    public void SetDestination(string newDestination)
    {
        if (string.IsNullOrWhiteSpace(newDestination)) throw new ArgumentException("Destination must be a valid path", nameof(newDestination));
        destination = newDestination;
        Directory.CreateDirectory(destination);
        logPath = Path.Combine(destination, "backupLog.json");
        LoadLog();
    }

    // Accept an optional variant (e.g., color) to store saves under a variant subfolder
    public int Backup(IMediaSource source, string? variant = null)
    {
        var files = source.GetSaveFiles();
        int count = 0;

        // New: store per-system under handheldsaves/{system}/{variant?}/Saves
        var systemName = string.IsNullOrEmpty(source.HumanName) ? source.Name : source.HumanName;
        var safeSystem = SanitizeFolderName(systemName);
        var destFolder = string.IsNullOrEmpty(variant)
            ? Path.Combine(destination, "handheldsaves", safeSystem, "Saves")
            : Path.Combine(destination, "handheldsaves", safeSystem, SanitizeFolderName(variant), "Saves");
        Directory.CreateDirectory(destFolder);

        // If there are files already in the destination (previous backup), archive them with timestamp
        try
        {
            var existingFiles = Directory.GetFiles(destFolder, "*", SearchOption.TopDirectoryOnly);
            if (existingFiles.Length > 0)
            {
                var parentFolder = Path.GetDirectoryName(destFolder) ?? destFolder;
                var archiveFolder = Path.Combine(parentFolder, "Archives");
                Directory.CreateDirectory(archiveFolder);

                var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
                var zipName = $"Backup_{timestamp}.zip";
                var zipPath = Path.Combine(archiveFolder, zipName);

                // Create a temporary directory to copy existing files (so zip doesn't include parent folder structure)
                var tempDir = Path.Combine(Path.GetTempPath(), "GBACartBackup", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                foreach (var f in existingFiles)
                {
                    var destFile = Path.Combine(tempDir, Path.GetFileName(f));
                    File.Copy(f, destFile, true);
                }

                // Create zip from tempDir
                ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, false);

                // Clean up temp dir and remove original files
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch { }

                foreach (var f in existingFiles)
                {
                    try { File.Delete(f); } catch { }
                }
            }
        }
        catch
        {
            // If archiving fails, swallow and continue with the backup to avoid losing functionality
        }

        foreach (var file in files)
        {
            var gameName = Path.GetFileNameWithoutExtension(file);
            var destFile = Path.Combine(destFolder, Path.GetFileName(file));
            File.Copy(file, destFile, true);
            Log.LastBackups[gameName] = DateTime.Now;
            count++;
        }
        SaveLog();
        return count;
    }

    private static string SanitizeFolderName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "unknown";
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new System.Text.StringBuilder();
        foreach (var ch in name)
        {
            if (Array.IndexOf(invalid, ch) >= 0) sb.Append('_');
            else sb.Append(ch);
        }
        return sb.ToString().Trim();
    }

    [Obsolete("Use CloneCardRawAsync or CloneCardDirectoryAsync for async operations with progress and cancellation.")]
    public string CloneCard(IMediaSource source)
    {
        // Keep compatibility: attempt raw copy synchronously (may fail)
        var task = CloneCardRawAsync(source, null, CancellationToken.None);
        try
        {
            task.Wait();
            return task.Result;
        }
        catch (AggregateException)
        {
            // Fall back to directory copy
            var root = source.GetRootPath();
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var cloneDir = Path.Combine(destination, $"{source.VolumeLabel}_Clone_{timestamp}");
            CopyDirectory(root, cloneDir);
            return cloneDir;
        }
    }

    public async Task<string> CloneCardRawAsync(IMediaSource source, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var root = source.GetRootPath();
        if (root == null) throw new DirectoryNotFoundException("Source drive not found.");

        var driveRoot = Path.GetPathRoot(root)?.TrimEnd('\\'); // e.g. "E:"
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var imgFile = Path.Combine(destination, $"{source.VolumeLabel}_Clone_{timestamp}.img");

        if (string.IsNullOrEmpty(driveRoot))
            throw new InvalidOperationException("Unable to determine drive root.");

        // Try logical device path first (requires admin on some systems)
        var devicePath = $"\\\\.\\{driveRoot}"; // e.g. "\\.\\E:"

        try
        {
            using (var inStream = new FileStream(devicePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var outStream = new FileStream(imgFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4 * 1024 * 1024, FileOptions.WriteThrough))
            {
                var buffer = new byte[4 * 1024 * 1024]; // 4MB buffer
                long totalRead = 0;
                int read;
                long deviceSize = -1;
                try { if (inStream.CanSeek) deviceSize = inStream.Length; } catch { deviceSize = -1; }

                while ((read = await inStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await outStream.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                    totalRead += read;

                    if (deviceSize > 0)
                    {
                        var percent = (int)((totalRead * 100) / deviceSize);
                        progress?.Report(Math.Min(100, percent));
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                }

                progress?.Report(100);
                return imgFile;
            }
        }
        catch (OperationCanceledException)
        {
            try { if (File.Exists(imgFile)) File.Delete(imgFile); } catch { }
            throw;
        }
        catch (Exception ex)
        {
            // Cleanup partial file
            try { if (File.Exists(imgFile)) File.Delete(imgFile); } catch { }
            throw new IOException("Raw image clone failed. Administrator privileges or exclusive access may be required.", ex);
        }
    }

    public async Task<string> CloneCardDirectoryAsync(IMediaSource source, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var root = source.GetRootPath();
        if (root == null) throw new DirectoryNotFoundException("Source drive not found.");

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var cloneDir = Path.Combine(destination, $"{source.VolumeLabel}_Clone_{timestamp}");

        // Collect files to copy and total size
        var allFiles = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
        long totalBytes = 0;
        foreach (var f in allFiles)
        {
            try { totalBytes += new FileInfo(f).Length; } catch { }
        }

        Directory.CreateDirectory(cloneDir);

        long copiedBytes = 0;
        int lastPercent = 0;

        foreach (var file in allFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relative = Path.GetRelativePath(root, file);
            var target = Path.Combine(cloneDir, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target) ?? cloneDir);

            using (var inStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var outStream = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await inStream.CopyToAsync(outStream, 81920, cancellationToken).ConfigureAwait(false);
            }

            try { copiedBytes += new FileInfo(target).Length; } catch { }
            if (totalBytes > 0)
            {
                var percent = (int)((copiedBytes * 100) / totalBytes);
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    progress?.Report(percent);
                }
            }
        }

        progress?.Report(100);
        return cloneDir;
    }

    private void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var destFile = Path.Combine(destDir, Path.GetFileName(file));
            File.Copy(file, destFile, true);
        }
        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            var destSubDir = Path.Combine(destDir, Path.GetFileName(dir));
            CopyDirectory(dir, destSubDir);
        }
    }

    private void SaveLog()
    {
        var json = JsonConvert.SerializeObject(Log, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(logPath, json);
    }

    private void LoadLog()
    {
        if (!File.Exists(logPath)) return;
        var json = File.ReadAllText(logPath);
        var loaded = JsonConvert.DeserializeObject<BackupLog>(json);
        if (loaded != null) Log = loaded;
    }
}