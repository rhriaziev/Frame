using System.Collections.Concurrent;
using System.Diagnostics;
using FrameForge.Core.Telemetry;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace FrameForge.Infrastructure.Telemetry;

internal sealed class EtwFrameMonitor(FrameMetricsCalculator calculator) : IDisposable
{
    private const string SessionName = "FrameForge-FrameTelemetry";
    private static readonly Guid DxgiProviderGuid = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private static readonly Guid D3D9ProviderGuid = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");

    private readonly ConcurrentDictionary<int, string> _processNames = new();
    private TraceEventSession? _session;
    private Thread? _processingThread;
    private volatile bool _isRunning;

    public bool IsRunning => _isRunning;

    public void Start()
    {
        if (_isRunning)
        {
            return;
        }

        try
        {
            TraceEventSession.GetActiveSession(SessionName)?.Stop();
        }
        catch
        {
        }

        try
        {
            _session = new TraceEventSession(SessionName);
            _session.EnableProvider(DxgiProviderGuid, TraceEventLevel.Informational, ulong.MaxValue);
            _session.EnableProvider(D3D9ProviderGuid, TraceEventLevel.Informational, ulong.MaxValue);

            _session.Source.Dynamic.All += OnTraceEvent;

            _isRunning = true;
            _processingThread = new Thread(ProcessEvents)
            {
                IsBackground = true,
                Name = "FrameForge-ETW"
            };
            _processingThread.Start();
        }
        catch
        {
            Stop();
        }
    }

    public void Stop()
    {
        _isRunning = false;

        try
        {
            _session?.Stop();
        }
        catch
        {
        }

        try
        {
            _session?.Dispose();
        }
        catch
        {
        }

        _session = null;
        _processingThread = null;
    }

    public void Dispose() => Stop();

    private void ProcessEvents()
    {
        try
        {
            _session?.Source.Process();
        }
        catch
        {
        }
        finally
        {
            _isRunning = false;
        }
    }

    private void OnTraceEvent(TraceEvent data)
    {
        var pid = data.ProcessID;
        if (pid <= 4)
        {
            return;
        }

        if (data.ProviderGuid == DxgiProviderGuid)
        {
            var id = (int)data.ID;
            if (id is 42 or 55)
            {
                calculator.RecordPresentStart(pid, ResolveProcessName(pid, data.ProcessName), data.TimeStampRelativeMSec);
            }
            else if (id is 43 or 56)
            {
                calculator.RecordPresentStop(pid, data.TimeStampRelativeMSec);
            }
        }
        else if (data.ProviderGuid == D3D9ProviderGuid)
        {
            var id = (int)data.ID;
            if (id == 1)
            {
                calculator.RecordPresentStart(pid, ResolveProcessName(pid, data.ProcessName), data.TimeStampRelativeMSec);
            }
            else if (id == 2)
            {
                calculator.RecordPresentStop(pid, data.TimeStampRelativeMSec);
            }
        }
    }

    private string ResolveProcessName(int pid, string? eventProcessName)
    {
        if (!string.IsNullOrWhiteSpace(eventProcessName))
        {
            _processNames[pid] = eventProcessName;
            return eventProcessName;
        }

        if (_processNames.TryGetValue(pid, out var cached))
        {
            return cached;
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            var name = process.ProcessName;
            _processNames[pid] = name;
            return name;
        }
        catch
        {
            return $"pid:{pid}";
        }
    }
}
