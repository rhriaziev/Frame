using System.Diagnostics;
using FrameForge.Core.Games;
using FrameForge.Core.Telemetry;

namespace FrameForge.Infrastructure.Telemetry;

public sealed class WindowsProcessMonitor : IProcessMonitor
{
    public RunningGameMatch? FindRunningGame(IReadOnlyList<GameProfile> profiles)
    {
        if (profiles.Count == 0)
        {
            return null;
        }

        var map = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            if (profile.ProcessNames is null)
            {
                continue;
            }

            foreach (var procName in profile.ProcessNames)
            {
                var normalized = NormalizeProcessName(procName);
                if (!string.IsNullOrEmpty(normalized) && !map.ContainsKey(normalized))
                {
                    map[normalized] = profile;
                }
            }
        }

        if (map.Count == 0)
        {
            return null;
        }

        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch
        {
            return null;
        }

        RunningGameMatch? match = null;
        foreach (var proc in processes)
        {
            try
            {
                if (match is null)
                {
                    var name = NormalizeProcessName(proc.ProcessName);
                    if (map.TryGetValue(name, out var matchedProfile))
                    {
                        match = new RunningGameMatch(matchedProfile.Id, proc.ProcessName, proc.Id);
                    }
                }
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        return match;
    }

    private static string NormalizeProcessName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var trimmed = raw.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^4]
            : trimmed;
    }
}