using System.Runtime.InteropServices;
using FrameForge.Core.Hardware;

namespace FrameForge.Infrastructure.Hardware;

internal static class DisplayNative
{
    private const int EnumCurrentSettings = -1;

    public static DisplayInfo? GetPrimaryDisplay()
    {
        var devMode = new DevMode
        {
            dmSize = (ushort)Marshal.SizeOf<DevMode>()
        };

        if (!EnumDisplaySettingsW(null, EnumCurrentSettings, ref devMode))
        {
            return null;
        }

        var width = (int)devMode.dmPelsWidth;
        var height = (int)devMode.dmPelsHeight;
        var refresh = (int)devMode.dmDisplayFrequency;

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        return new DisplayInfo(width, height, refresh > 0 ? refresh : 60);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool EnumDisplaySettingsW(string? lpszDeviceName, int iModeNum, ref DevMode lpDevMode);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }
}
