using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using FrameForge.Core.Telemetry;

namespace FrameForge.Infrastructure.Telemetry;

internal sealed class SystemMetricsNative : IDisposable
{
    private readonly int _baseClockMhz;
    private PerformanceCounter? _cpuPerfCounter;
    private bool _cpuCounterChecked;
    private ulong _prevIdle;
    private ulong _prevKernel;
    private ulong _prevUser;
    private bool _hasPrevTimes;
    private DateTime _lastThermalPollUtc = DateTime.MinValue;
    private double? _cachedCpuTempC;
    private double _lastSchedulingLatencyMs = 0.2;

    public SystemMetricsNative()
    {
        _baseClockMhz = QueryBaseClockMhz();
        TrySampleCpuLoad();
    }

    public CpuTelemetry SampleCpu()
    {
        var load = TrySampleCpuLoad();
        var clockMhz = TrySampleCpuClockMhz();
        var tempC = TrySampleThermalZoneTempC();

        return new CpuTelemetry(
            LoadPercent: Math.Round(load, 1),
            EffectiveClockMhz: clockMhz,
            TemperatureC: tempC);
    }

    public MemoryTelemetry SampleMemory()
    {
        var memStatus = new MemoryStatusEx
        {
            dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };

        if (!GlobalMemoryStatusEx(ref memStatus))
        {
            return new MemoryTelemetry(0, 0);
        }

        const double bytesPerGb = 1024d * 1024d * 1024d;
        var totalGb = Math.Round(memStatus.ullTotalPhys / bytesPerGb, 1);
        var usedGb = Math.Round((memStatus.ullTotalPhys - memStatus.ullAvailPhys) / bytesPerGb, 1);

        return new MemoryTelemetry(usedGb, totalGb);
    }

    public double SampleGpu3DEngineFallbackLoad()
    {
        try
        {
            var category = new PerformanceCounterCategory("GPU Engine");
            var instanceNames = category.GetInstanceNames()
                .Where(n => n.Contains("engtype_3D", StringComparison.OrdinalIgnoreCase))
                .ToList();

            double maxUtil = 0;
            foreach (var name in instanceNames)
            {
                using var counter = new PerformanceCounter("GPU Engine", "Utilization Percentage", name, true);
                var val = counter.NextValue();
                if (val > maxUtil)
                {
                    maxUtil = val;
                }
            }

            return Math.Clamp(Math.Round(maxUtil, 1), 0.0, 100.0);
        }
        catch
        {
            return 0.0;
        }
    }

    public double MeasureSchedulingLatencyMs()
    {
        var sw = Stopwatch.StartNew();
        Thread.Yield();
        sw.Stop();
        var currentMs = sw.Elapsed.TotalMilliseconds;
        _lastSchedulingLatencyMs = Math.Round((_lastSchedulingLatencyMs * 0.6) + (currentMs * 0.4), 2);
        return _lastSchedulingLatencyMs;
    }

    public void Dispose()
    {
        _cpuPerfCounter?.Dispose();
        _cpuPerfCounter = null;
    }

    private double TrySampleCpuLoad()
    {
        if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt))
        {
            return 0;
        }

        var idle = FileTimeToUlong(idleFt);
        var kernel = FileTimeToUlong(kernelFt);
        var user = FileTimeToUlong(userFt);

        if (!_hasPrevTimes)
        {
            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;
            _hasPrevTimes = true;
            return 0;
        }

        var idleDelta = idle - _prevIdle;
        var kernelDelta = kernel - _prevKernel;
        var userDelta = user - _prevUser;

        _prevIdle = idle;
        _prevKernel = kernel;
        _prevUser = user;

        var total = kernelDelta + userDelta;
        if (total == 0)
        {
            return 0;
        }

        var busy = total > idleDelta ? total - idleDelta : 0;
        return Math.Clamp((double)busy / total * 100.0, 0.0, 100.0);
    }

    private int? TrySampleCpuClockMhz()
    {
        if (_baseClockMhz <= 0)
        {
            return null;
        }

        try
        {
            if (!_cpuCounterChecked)
            {
                _cpuCounterChecked = true;
                _cpuPerfCounter = new PerformanceCounter("Processor Information", "% Processor Performance", "_Total", true);
                _ = _cpuPerfCounter.NextValue();
            }

            if (_cpuPerfCounter is null)
            {
                return _baseClockMhz;
            }

            var perfPct = _cpuPerfCounter.NextValue();
            if (perfPct <= 1.0f)
            {
                return _baseClockMhz;
            }

            return (int)Math.Round(_baseClockMhz * (perfPct / 100.0));
        }
        catch
        {
            return _baseClockMhz;
        }
    }

    private double? TrySampleThermalZoneTempC()
    {
        var now = DateTime.UtcNow;
        if ((now - _lastThermalPollUtc).TotalSeconds < 2.0)
        {
            return _cachedCpuTempC;
        }

        _lastThermalPollUtc = now;

        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\CIMV2",
                "SELECT Name, Temperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation");

            double? highestValidC = null;
            foreach (var obj in searcher.Get())
            {
                var kelvin = Convert.ToDouble(obj["Temperature"] ?? 0);
                var celsius = kelvin > 200.0 ? kelvin - 273.15 : kelvin;
                if (celsius is >= 15.0 and <= 115.0)
                {
                    if (!highestValidC.HasValue || celsius > highestValidC.Value)
                    {
                        highestValidC = Math.Round(celsius, 1);
                    }
                }
            }

            _cachedCpuTempC = highestValidC;
        }
        catch
        {
        }

        return _cachedCpuTempC;
    }

    private static int QueryBaseClockMhz()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT MaxClockSpeed FROM Win32_Processor");
            foreach (var obj in searcher.Get())
            {
                return Convert.ToInt32(obj["MaxClockSpeed"] ?? 0);
            }
        }
        catch
        {
        }

        return 0;
    }

    private static ulong FileTimeToUlong(FileTime ft) =>
        ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FileTime lpIdleTime, out FileTime lpKernelTime, out FileTime lpUserTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }
}
