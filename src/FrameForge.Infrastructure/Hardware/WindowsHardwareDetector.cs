using System.Management;
using FrameForge.Core.Hardware;

namespace FrameForge.Infrastructure.Hardware;

public sealed class WindowsHardwareDetector : IHardwareDetector
{
    public HardwareProfile Detect()
    {
        var gpu = DetectGpu();
        var cpu = DetectCpu();
        var memory = DetectMemory();
        var display = DetectDisplay();

        return new HardwareProfile(gpu, cpu, memory, display);
    }

    private static GpuInfo DetectGpu()
    {
        try
        {
            var dxgiGpu = DxgiNative.GetPrimaryGpu();
            if (dxgiGpu is not null && !string.IsNullOrWhiteSpace(dxgiGpu.Description))
            {
                var vendor = MapPciVendor(dxgiGpu.VendorId, dxgiGpu.Description);
                var dlss = GpuCatalog.SupportsDlss(dxgiGpu.Description, vendor);
                var rt = GpuCatalog.SupportsRayTracing(dxgiGpu.Description, vendor);
                return new GpuInfo(dxgiGpu.Description, vendor, dxgiGpu.DedicatedVideoMemory, dlss, rt);
            }
        }
        catch
        {
        }

        return DetectGpuViaWmi();
    }

    private static GpuInfo DetectGpuViaWmi()
    {
        var bestName = "Unknown GPU";
        ulong bestVram = 0;

        using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
        foreach (var obj in searcher.Get())
        {
            var name = obj["Name"]?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var vram = Convert.ToUInt64(obj["AdapterRAM"] ?? 0UL);
            if (vram >= bestVram || bestName == "Unknown GPU")
            {
                bestName = name;
                bestVram = vram;
            }
        }

        var vendor = GpuCatalog.DetectVendor(bestName);
        return new GpuInfo(
            bestName,
            vendor,
            bestVram,
            GpuCatalog.SupportsDlss(bestName, vendor),
            GpuCatalog.SupportsRayTracing(bestName, vendor));
    }

    private static CpuInfo DetectCpu()
    {
        var name = "Unknown CPU";
        var physicalCores = Environment.ProcessorCount;
        var logicalProcessors = Environment.ProcessorCount;

        using var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");
        foreach (var obj in searcher.Get())
        {
            var rawName = obj["Name"]?.ToString()?.Trim();
            if (!string.IsNullOrWhiteSpace(rawName))
            {
                name = rawName;
            }

            physicalCores = Convert.ToInt32(obj["NumberOfCores"] ?? physicalCores);
            logicalProcessors = Convert.ToInt32(obj["NumberOfLogicalProcessors"] ?? logicalProcessors);
            break;
        }

        return new CpuInfo(name, physicalCores, logicalProcessors);
    }

    private static MemoryInfo DetectMemory()
    {
        ulong totalBytes = 0;
        using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
        foreach (var obj in searcher.Get())
        {
            totalBytes = Convert.ToUInt64(obj["TotalPhysicalMemory"] ?? 0UL);
            break;
        }

        return new MemoryInfo(totalBytes);
    }

    private static DisplayInfo DetectDisplay()
    {
        var native = DisplayNative.GetPrimaryDisplay();
        if (native is not null)
        {
            return native;
        }

        using var searcher = new ManagementObjectSearcher("SELECT CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
        foreach (var obj in searcher.Get())
        {
            var width = Convert.ToInt32(obj["CurrentHorizontalResolution"] ?? 0);
            var height = Convert.ToInt32(obj["CurrentVerticalResolution"] ?? 0);
            var refresh = Convert.ToInt32(obj["CurrentRefreshRate"] ?? 60);

            if (width > 0 && height > 0)
            {
                return new DisplayInfo(width, height, refresh > 0 ? refresh : 60);
            }
        }

        return new DisplayInfo(1920, 1080, 60);
    }

    private static GpuVendor MapPciVendor(uint vendorId, string gpuName) => vendorId switch
    {
        0x10DE => GpuVendor.Nvidia,
        0x1002 => GpuVendor.Amd,
        0x8086 => GpuVendor.Intel,
        _ => GpuCatalog.DetectVendor(gpuName)
    };
}
