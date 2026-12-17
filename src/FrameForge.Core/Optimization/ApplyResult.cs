namespace FrameForge.Core.Optimization;

public sealed record ApplyResult(
    bool Success,
    int AppliedChanges,
    string? BackupPath,
    string Message);
