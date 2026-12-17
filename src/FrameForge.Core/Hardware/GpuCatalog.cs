namespace FrameForge.Core.Hardware;

public static class GpuCatalog
{
    private sealed record GpuEntry(string Pattern, int Score, GpuVendor Vendor, bool SupportsDlss, bool SupportsRayTracing);

    private static readonly IReadOnlyList<GpuEntry> Entries =
    [
        new("rtx 5090", 100, GpuVendor.Nvidia, true, true),
        new("rtx 5080", 94, GpuVendor.Nvidia, true, true),
        new("rtx 5070 ti", 86, GpuVendor.Nvidia, true, true),
        new("rtx 5070", 78, GpuVendor.Nvidia, true, true),

        new("rtx 4090", 98, GpuVendor.Nvidia, true, true),
        new("rtx 4080 super", 90, GpuVendor.Nvidia, true, true),
        new("rtx 4080", 88, GpuVendor.Nvidia, true, true),
        new("rtx 4070 ti super", 83, GpuVendor.Nvidia, true, true),
        new("rtx 4070 ti", 80, GpuVendor.Nvidia, true, true),
        new("rtx 4070 super", 77, GpuVendor.Nvidia, true, true),
        new("rtx 4070", 73, GpuVendor.Nvidia, true, true),
        new("rtx 4060 ti", 67, GpuVendor.Nvidia, true, true),
        new("rtx 4060", 62, GpuVendor.Nvidia, true, true),

        new("rtx 3090 ti", 84, GpuVendor.Nvidia, true, true),
        new("rtx 3090", 80, GpuVendor.Nvidia, true, true),
        new("rtx 3080 ti", 78, GpuVendor.Nvidia, true, true),
        new("rtx 3080", 74, GpuVendor.Nvidia, true, true),
        new("rtx 3070 ti", 66, GpuVendor.Nvidia, true, true),
        new("rtx 3070", 63, GpuVendor.Nvidia, true, true),
        new("rtx 3060 ti", 58, GpuVendor.Nvidia, true, true),
        new("rtx 3060", 51, GpuVendor.Nvidia, true, true),
        new("rtx 3050", 38, GpuVendor.Nvidia, true, true),

        new("rtx 2080 ti", 65, GpuVendor.Nvidia, true, true),
        new("rtx 2080 super", 59, GpuVendor.Nvidia, true, true),
        new("rtx 2080", 56, GpuVendor.Nvidia, true, true),
        new("rtx 2070 super", 52, GpuVendor.Nvidia, true, true),
        new("rtx 2070", 48, GpuVendor.Nvidia, true, true),
        new("rtx 2060 super", 45, GpuVendor.Nvidia, true, true),
        new("rtx 2060", 41, GpuVendor.Nvidia, true, true),

        new("gtx 1660 ti", 36, GpuVendor.Nvidia, false, false),
        new("gtx 1660 super", 35, GpuVendor.Nvidia, false, false),
        new("gtx 1660", 33, GpuVendor.Nvidia, false, false),
        new("gtx 1650 super", 29, GpuVendor.Nvidia, false, false),
        new("gtx 1650", 24, GpuVendor.Nvidia, false, false),
        new("gtx 1080 ti", 50, GpuVendor.Nvidia, false, false),
        new("gtx 1080", 42, GpuVendor.Nvidia, false, false),
        new("gtx 1070 ti", 38, GpuVendor.Nvidia, false, false),
        new("gtx 1070", 35, GpuVendor.Nvidia, false, false),
        new("gtx 1060", 26, GpuVendor.Nvidia, false, false),
        new("gtx 1050 ti", 19, GpuVendor.Nvidia, false, false),
        new("gtx 1050", 16, GpuVendor.Nvidia, false, false),

        new("rx 9070 xt", 84, GpuVendor.Amd, false, true),
        new("rx 9070", 76, GpuVendor.Amd, false, true),
        new("rx 7900 xtx", 91, GpuVendor.Amd, false, true),
        new("rx 7900 xt", 84, GpuVendor.Amd, false, true),
        new("rx 7900 gre", 76, GpuVendor.Amd, false, true),
        new("rx 7800 xt", 73, GpuVendor.Amd, false, true),
        new("rx 7700 xt", 66, GpuVendor.Amd, false, true),
        new("rx 7600 xt", 55, GpuVendor.Amd, false, true),
        new("rx 7600", 51, GpuVendor.Amd, false, true),

        new("rx 6950 xt", 79, GpuVendor.Amd, false, true),
        new("rx 6900 xt", 75, GpuVendor.Amd, false, true),
        new("rx 6800 xt", 72, GpuVendor.Amd, false, true),
        new("rx 6800", 66, GpuVendor.Amd, false, true),
        new("rx 6750 xt", 60, GpuVendor.Amd, false, true),
        new("rx 6700 xt", 57, GpuVendor.Amd, false, true),
        new("rx 6650 xt", 50, GpuVendor.Amd, false, true),
        new("rx 6600 xt", 48, GpuVendor.Amd, false, true),
        new("rx 6600", 43, GpuVendor.Amd, false, true),
        new("rx 6500 xt", 27, GpuVendor.Amd, false, false),

        new("rx 5700 xt", 49, GpuVendor.Amd, false, false),
        new("rx 5700", 45, GpuVendor.Amd, false, false),
        new("rx 5600 xt", 40, GpuVendor.Amd, false, false),
        new("rx 5500 xt", 31, GpuVendor.Amd, false, false),
        new("rx 590", 29, GpuVendor.Amd, false, false),
        new("rx 580", 26, GpuVendor.Amd, false, false),
        new("rx 570", 22, GpuVendor.Amd, false, false),

        new("arc b580", 56, GpuVendor.Intel, false, true),
        new("arc b570", 49, GpuVendor.Intel, false, true),
        new("arc a770", 50, GpuVendor.Intel, false, true),
        new("arc a750", 46, GpuVendor.Intel, false, true),
        new("arc a580", 38, GpuVendor.Intel, false, true),
        new("arc a380", 22, GpuVendor.Intel, false, true)
    ];

    public static GpuVendor DetectVendor(string gpuName)
    {
        if (string.IsNullOrWhiteSpace(gpuName))
        {
            return GpuVendor.Unknown;
        }

        var normalized = Normalize(gpuName);
        if (normalized.Contains("nvidia") || normalized.Contains("geforce") || normalized.Contains("rtx") || normalized.Contains("gtx"))
        {
            return GpuVendor.Nvidia;
        }

        if (normalized.Contains("amd") || normalized.Contains("radeon") || normalized.Contains("rx "))
        {
            return GpuVendor.Amd;
        }

        if (normalized.Contains("intel") || normalized.Contains("arc ") || normalized.Contains("uhd") || normalized.Contains("iris"))
        {
            return GpuVendor.Intel;
        }

        return GpuVendor.Unknown;
    }

    public static bool SupportsDlss(string gpuName, GpuVendor vendor)
    {
        if (vendor != GpuVendor.Nvidia && DetectVendor(gpuName) != GpuVendor.Nvidia)
        {
            return false;
        }

        return Normalize(gpuName).Contains("rtx");
    }

    public static bool SupportsRayTracing(string gpuName, GpuVendor vendor)
    {
        var entry = FindEntry(gpuName);
        if (entry is not null)
        {
            return entry.SupportsRayTracing;
        }

        return SupportsDlss(gpuName, vendor);
    }

    public static int EstimateScore(GpuInfo gpu)
    {
        var entry = FindEntry(gpu.Name);
        if (entry is not null)
        {
            var isLaptop = IsLaptopVariant(gpu.Name);
            var baseScore = isLaptop ? (int)Math.Round(entry.Score * 0.82) : entry.Score;
            return Math.Clamp(baseScore, 10, 100);
        }

        return EstimateFallbackScore(gpu.VramGb);
    }

    private static GpuEntry? FindEntry(string gpuName)
    {
        if (string.IsNullOrWhiteSpace(gpuName))
        {
            return null;
        }

        var normalized = Normalize(gpuName);
        foreach (var entry in Entries)
        {
            if (normalized.Contains(entry.Pattern, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    private static bool IsLaptopVariant(string gpuName)
    {
        var normalized = Normalize(gpuName);
        return normalized.Contains("laptop") || normalized.Contains("mobile") || normalized.Contains("max-q");
    }

    private static int EstimateFallbackScore(double vramGb) => vramGb switch
    {
        >= 20 => 84,
        >= 16 => 74,
        >= 12 => 64,
        >= 8 => 52,
        >= 6 => 38,
        >= 4 => 25,
        _ => 15
    };

    private static string Normalize(string value) =>
        string.Join(' ', value.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
