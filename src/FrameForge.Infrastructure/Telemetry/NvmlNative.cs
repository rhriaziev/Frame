using System.Runtime.InteropServices;
using FrameForge.Core.Telemetry;

namespace FrameForge.Infrastructure.Telemetry;

internal sealed class NvmlGpuProbe : IDisposable
{
    private const int NvmlSuccess = 0;
    private const int NvmlTemperatureGpu = 0;
    private const int NvmlClockGraphics = 0;
    private const int NvmlClockMem = 2;

    private readonly object _sync = new();
    private bool _initialized;
    private bool _unavailable;
    private IntPtr _deviceHandle;

    public GpuTelemetry? TrySample()
    {
        lock (_sync)
        {
            if (_unavailable)
            {
                return null;
            }

            if (!_initialized && !TryInitialize())
            {
                _unavailable = true;
                return null;
            }

            try
            {
                double load = 0;
                if (nvmlDeviceGetUtilizationRates(_deviceHandle, out var utilization) == NvmlSuccess)
                {
                    load = utilization.Gpu;
                }

                double? tempC = null;
                if (nvmlDeviceGetTemperature(_deviceHandle, NvmlTemperatureGpu, out var temp) == NvmlSuccess)
                {
                    tempC = temp;
                }

                double vramUsedGb = 0;
                double vramTotalGb = 0;
                if (nvmlDeviceGetMemoryInfo(_deviceHandle, out var memInfo) == NvmlSuccess)
                {
                    const double bytesPerGb = 1024d * 1024d * 1024d;
                    vramUsedGb = Math.Round(memInfo.Used / bytesPerGb, 2);
                    vramTotalGb = Math.Round(memInfo.Total / bytesPerGb, 1);
                }

                int? coreClock = null;
                if (nvmlDeviceGetClockInfo(_deviceHandle, NvmlClockGraphics, out var graphicsClock) == NvmlSuccess)
                {
                    coreClock = (int)graphicsClock;
                }

                int? memClock = null;
                if (nvmlDeviceGetClockInfo(_deviceHandle, NvmlClockMem, out var memoryClock) == NvmlSuccess)
                {
                    memClock = (int)memoryClock;
                }

                double? powerWatts = null;
                if (nvmlDeviceGetPowerUsage(_deviceHandle, out var powerMw) == NvmlSuccess)
                {
                    powerWatts = Math.Round(powerMw / 1000.0, 1);
                }

                int? fanPercent = null;
                if (nvmlDeviceGetFanSpeed(_deviceHandle, out var fan) == NvmlSuccess)
                {
                    fanPercent = (int)fan;
                }

                return new GpuTelemetry(
                    LoadPercent: Math.Clamp(load, 0.0, 100.0),
                    TemperatureC: tempC,
                    VramUsedGb: vramUsedGb,
                    VramTotalGb: vramTotalGb,
                    CoreClockMhz: coreClock,
                    MemoryClockMhz: memClock,
                    PowerWatts: powerWatts,
                    FanSpeedPercent: fanPercent,
                    Source: "NVML");
            }
            catch
            {
                return null;
            }
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_initialized)
            {
                try
                {
                    nvmlShutdown();
                }
                catch
                {
                }

                _initialized = false;
                _deviceHandle = IntPtr.Zero;
            }
        }
    }

    private bool TryInitialize()
    {
        try
        {
            if (nvmlInit_v2() != NvmlSuccess)
            {
                return false;
            }

            if (nvmlDeviceGetHandleByIndex_v2(0, out _deviceHandle) != NvmlSuccess || _deviceHandle == IntPtr.Zero)
            {
                nvmlShutdown();
                return false;
            }

            _initialized = true;
            return true;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlInit_v2();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlShutdown();

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtilization utilization);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out NvmlMemory memory);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint power);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint clock);

    [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int nvmlDeviceGetFanSpeed(IntPtr device, out uint speed);

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlUtilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlMemory
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }
}
