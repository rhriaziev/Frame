using System.Runtime.InteropServices;

namespace FrameForge.Infrastructure.Hardware;

internal static class DxgiNative
{
    private const uint DxgiAdapterFlagSoftware = 2;
    private const int DxgiErrorNotFound = unchecked((int)0x887A0002);

    internal sealed record DxgiGpuCandidate(string Description, uint VendorId, ulong DedicatedVideoMemory);

    public static DxgiGpuCandidate? GetPrimaryGpu()
    {
        var factoryGuid = typeof(IDXGIFactory1).GUID;
        if (CreateDXGIFactory1(ref factoryGuid, out var factory) != 0 || factory is null)
        {
            return null;
        }

        try
        {
            DxgiGpuCandidate? best = null;
            uint index = 0;

            while (true)
            {
                var hr = factory.EnumAdapters1(index++, out var adapter);
                if (hr == DxgiErrorNotFound || hr != 0 || adapter is null)
                {
                    break;
                }

                try
                {
                    adapter.GetDesc1(out var desc);
                    if ((desc.Flags & DxgiAdapterFlagSoftware) != 0)
                    {
                        continue;
                    }

                    var vram = (ulong)desc.DedicatedVideoMemory;
                    if (best is null || vram > best.DedicatedVideoMemory)
                    {
                        best = new DxgiGpuCandidate(desc.Description.Trim(), desc.VendorId, vram);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(adapter);
                }
            }

            return best;
        }
        finally
        {
            Marshal.ReleaseComObject(factory);
        }
    }

    [DllImport("dxgi.dll", ExactSpelling = true)]
    private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IDXGIFactory1? ppFactory);

    [ComImport]
    [Guid("770aae78-f26f-4dba-a829-253c83d1b387")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIFactory1
    {
        void SetPrivateData();
        void SetPrivateDataInterface();
        void GetPrivateData();
        void GetParent();
        void EnumAdapters();
        void MakeWindowAssociation();
        void GetWindowAssociation();
        void CreateSwapChain();
        void CreateSoftwareAdapter();

        [PreserveSig]
        int EnumAdapters1(uint adapter, [MarshalAs(UnmanagedType.Interface)] out IDXGIAdapter1? ppAdapter);

        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsCurrent();
    }

    [ComImport]
    [Guid("29038f61-3839-4626-91fd-086879011a05")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter1
    {
        void SetPrivateData();
        void SetPrivateDataInterface();
        void GetPrivateData();
        void GetParent();
        void EnumOutputs();
        void GetDesc();
        void CheckInterfaceSupport();
        void GetDesc1(out DxgiAdapterDesc1 pDesc);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DxgiAdapterDesc1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public uint VendorId;
        public uint DeviceId;
        public uint SubSysId;
        public uint Revision;
        public nuint DedicatedVideoMemory;
        public nuint DedicatedSystemMemory;
        public nuint SharedSystemMemory;
        public Luid AdapterLuid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid
    {
        public uint LowPart;
        public int HighPart;
    }
}
