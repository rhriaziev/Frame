namespace FrameForge.Core.Hardware;

public sealed record GpuInfo(
    string Name,
    GpuVendor Vendor,
    ulong DedicatedVramBytes,
    bool SupportsDlss,
    bool SupportsRayTracing)
{
    public double VramGb => Math.Round(DedicatedVramBytes / (1024d * 1024d * 1024d), 1);
}

public sealed record CpuInfo(
    string Name,
    int PhysicalCores,
    int LogicalProcessors);

public sealed record MemoryInfo(ulong TotalBytes)
{
    public double TotalGb => Math.Round(TotalBytes / (1024d * 1024d * 1024d), 1);
}

public sealed record DisplayInfo(
    int Width,
    int Height,
    int RefreshRateHz)
{
    public long PixelCount => (long)Width * Height;
}

public sealed record HardwareProfile(
    GpuInfo Gpu,
    CpuInfo Cpu,
    MemoryInfo Memory,
    DisplayInfo Display);
