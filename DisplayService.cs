using System.Runtime.InteropServices;

namespace DisplayManager;

public sealed record DisplayMode(int Width, int Height, int Refresh);

public static class DisplayService
{
    // ---------- WinAPI ----------
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODEW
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

    private const int ENUM_CURRENT_SETTINGS = -1;

    private const uint DM_PELSWIDTH          = 0x00080000;
    private const uint DM_PELSHEIGHT         = 0x00100000;
    private const uint DM_DISPLAYFREQUENCY   = 0x00400000;

    private const uint CDS_UPDATEREGISTRY = 0x00000001;
    private const uint CDS_TEST           = 0x00000002;

    private const int DISP_CHANGE_SUCCESSFUL = 0;
    private const int DISP_CHANGE_RESTART    = 1;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsW(
        string? deviceName, int modeNum, ref DEVMODEW devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsExW(
        string? deviceName, ref DEVMODEW devMode, IntPtr hwnd, uint flags, IntPtr lParam);

    private static DEVMODEW NewDevMode() => new()
    {
        dmSize = (ushort)Marshal.SizeOf<DEVMODEW>(),
        dmDeviceName = "",
        dmFormName = ""
    };

    // ---------- Public API ----------

    public static DisplayMode? GetCurrent()
    {
        var dm = NewDevMode();
        if (!EnumDisplaySettingsW(null, ENUM_CURRENT_SETTINGS, ref dm))
            return null;
        return new DisplayMode((int)dm.dmPelsWidth, (int)dm.dmPelsHeight, (int)dm.dmDisplayFrequency);
    }

    public static List<DisplayMode> ListModes()
    {
        var result = new List<DisplayMode>();
        var dm = NewDevMode();
        for (int i = 0; EnumDisplaySettingsW(null, i, ref dm); i++)
        {
            result.Add(new DisplayMode((int)dm.dmPelsWidth, (int)dm.dmPelsHeight, (int)dm.dmDisplayFrequency));
        }
        // Уникальные, отсортированные
        return result
            .Distinct()
            .OrderBy(m => m.Width).ThenBy(m => m.Height).ThenBy(m => m.Refresh)
            .ToList();
    }

    public static bool IsSupported(int w, int h, int r)
        => ListModes().Any(m => m.Width == w && m.Height == h && Math.Abs(m.Refresh - r) <= 1);

    /// <summary>Применяет режим. Возвращает (ok, message).</summary>
    public static (bool ok, string message) Apply(int width, int height, int refresh)
    {
        var dm = NewDevMode();
        dm.dmPelsWidth        = (uint)width;
        dm.dmPelsHeight       = (uint)height;
        dm.dmDisplayFrequency = (uint)refresh;
        dm.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;

        // 1) Тест
        int test = ChangeDisplaySettingsExW(null, ref dm, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
        if (test != DISP_CHANGE_SUCCESSFUL && test != DISP_CHANGE_RESTART)
            return (false, $"Режим {width}×{height} @ {refresh} Гц не может быть применён (код {test}).");

        // 2) Применение
        int res = ChangeDisplaySettingsExW(null, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
        if (res == DISP_CHANGE_SUCCESSFUL)
            return (true, "Режим применён.");
        if (res == DISP_CHANGE_RESTART)
            return (true, "Режим применён. Для полного эффекта может потребоваться перезагрузка.");

        return (false, $"Не удалось применить режим (код {res}).");
    }
}