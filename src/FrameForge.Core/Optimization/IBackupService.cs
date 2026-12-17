namespace FrameForge.Core.Optimization;

public sealed record BackupRecord(
    string BackupPath,
    DateTime CreatedAtUtc,
    string OriginalPath);

public interface IBackupService
{
    BackupRecord CreateBackup(string gameId, string configFilePath);
    IReadOnlyList<BackupRecord> GetBackups(string gameId);
    bool RestoreLatest(string gameId, string targetConfigPath);
}
