namespace FrameForge.Core.Optimization;

public sealed class OptimizationApplier(
    IConfigAdapterFactory adapterFactory,
    IBackupService backupService) : IOptimizationApplier
{
    public ApplyResult Apply(OptimizationPlan plan)
    {
        var configPath = plan.Game.ConfigFilePath;
        if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
        {
            return new ApplyResult(false, 0, null, "Configuration file was not found.");
        }

        var updates = plan.Changes
            .Where(c => c.IsChanged)
            .ToDictionary(c => c.Key, c => c.RecommendedValue, StringComparer.OrdinalIgnoreCase);

        if (updates.Count == 0)
        {
            return new ApplyResult(true, 0, null, "All settings already match the recommended preset.");
        }

        var backup = backupService.CreateBackup(plan.Game.Profile.Id, configPath);
        var originalContent = File.ReadAllText(configPath);
        var adapter = adapterFactory.GetAdapter(plan.Game.Profile.ConfigFormat);
        var updatedContent = adapter.ApplyValues(originalContent, updates);

        WriteAtomically(configPath, updatedContent);

        return new ApplyResult(
            true,
            updates.Count,
            backup.BackupPath,
            $"Applied {updates.Count} setting(s). Backup saved.");
    }

    private static void WriteAtomically(string targetPath, string content)
    {
        var directory = Path.GetDirectoryName(targetPath)
            ?? throw new InvalidOperationException($"Cannot resolve directory for '{targetPath}'.");

        var tempPath = Path.Combine(directory, $".frameforge.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(tempPath, content);
            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
