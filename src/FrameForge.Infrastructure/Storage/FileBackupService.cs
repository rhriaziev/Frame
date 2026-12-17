using System.Globalization;
using FrameForge.Core.Optimization;

namespace FrameForge.Infrastructure.Storage;

public sealed class FileBackupService : IBackupService
{
    private readonly string _backupRoot;

    public FileBackupService(string? backupRoot = null)
    {
        _backupRoot = backupRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FrameForge",
            "Backups");
    }

    public BackupRecord CreateBackup(string gameId, string configFilePath)
    {
        if (!File.Exists(configFilePath))
        {
            throw new FileNotFoundException("Configuration file to back up does not exist.", configFilePath);
        }

        var gameDir = Path.Combine(_backupRoot, SanitizeSegment(gameId));
        Directory.CreateDirectory(gameDir);

        var timestamp = DateTime.UtcNow;
        var fileName = Path.GetFileName(configFilePath);
        var backupFileName = $"{timestamp.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)}_{fileName}";
        var backupPath = Path.Combine(gameDir, backupFileName);

        File.Copy(configFilePath, backupPath, overwrite: true);
        return new BackupRecord(backupPath, timestamp, configFilePath);
    }

    public IReadOnlyList<BackupRecord> GetBackups(string gameId)
    {
        var gameDir = Path.Combine(_backupRoot, SanitizeSegment(gameId));
        if (!Directory.Exists(gameDir))
        {
            return [];
        }

        return Directory.EnumerateFiles(gameDir)
            .Select(path => new FileInfo(path))
            .OrderByDescending(info => info.CreationTimeUtc)
            .Select(info => new BackupRecord(info.FullName, info.CreationTimeUtc, string.Empty))
            .ToList();
    }

    public bool RestoreLatest(string gameId, string targetConfigPath)
    {
        var latest = GetBackups(gameId).FirstOrDefault();
        if (latest is null || !File.Exists(latest.BackupPath))
        {
            return false;
        }

        var targetDir = Path.GetDirectoryName(targetConfigPath);
        if (!string.IsNullOrEmpty(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        var tempPath = Path.Combine(targetDir ?? Path.GetTempPath(), $".frameforge.restore.{Guid.NewGuid():N}.tmp");
        try
        {
            File.Copy(latest.BackupPath, tempPath, overwrite: true);
            File.Move(tempPath, targetConfigPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }

        return true;
    }

    private static string SanitizeSegment(string segment)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(segment.Select(c => invalid.Contains(c) ? '_' : c));
    }
}
