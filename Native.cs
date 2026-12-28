using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: DisableRuntimeMarshalling]

namespace Caffeinator;

internal static unsafe partial class Native
{
    public const uint WM_NULL = 0x0000, WM_DESTROY = 0x0002, WM_SETTINGCHANGE = 0x001A, WM_TIMECHANGE = 0x001E,
        WM_CONTEXTMENU = 0x007B, WM_TIMER = 0x0113, WM_POWERBROADCAST = 0x0218, WM_DPICHANGED = 0x02E0,
        WM_APP = 0x8000;

    public const uint NIN_SELECT = 0x0400, NIN_KEYSELECT = 0x0401;
    public const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIM_SETVERSION = 4;
    public const uint NIF_MESSAGE = 0x01, NIF_ICON = 0x02, NIF_TIP = 0x04, NIF_INFO = 0x10, NIF_SHOWTIP = 0x80;
    public const uint NIIF_ERROR = 3, NOTIFYICON_VERSION_4 = 4;

    public const uint MF_GRAYED = 0x1, MF_CHECKED = 0x8, MF_POPUP = 0x10, MF_SEPARATOR = 0x800;
    public const uint TPM_RIGHTBUTTON = 0x2, TPM_RETURNCMD = 0x100;

    public const uint WS_EX_TOOLWINDOW = 0x80;
    public const int SM_CXSMICON = 49;

    public struct WindowClass
    {
        public uint Size, Style;
        public delegate* unmanaged<nint, uint, nuint, nint, nint> WndProc;
        public int ClassExtra, WindowExtra;
        public nint Instance, Icon, Cursor, Background;
        public char* MenuName, ClassName;
        public nint SmallIcon;
    }

    public struct Message
    {
        public nint Window;
        public uint Id;
        public nuint WParam;
        public nint LParam;
        public uint Time;
        public int X, Y;
        public uint Private;
    }

    public struct NotifyIconData
    {
        public uint Size;
        public nint Window;
        public uint Id, Flags, CallbackMessage;
        public nint Icon;
        public fixed char Tip[128];
        public uint State, StateMask;
        public fixed char Info[256];
        public uint Version;
        public fixed char InfoTitle[64];
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }

    [LibraryImport("user32", EntryPoint = "RegisterClassExW")]
    public static partial ushort RegisterClass(WindowClass* windowClass);

    [LibraryImport("user32", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint CreateWindow(uint exStyle, string className, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [LibraryImport("user32", EntryPoint = "DefWindowProcW")]
    public static partial nint DefWindowProc(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32")]
    public static partial int DestroyWindow(nint window);

    [LibraryImport("user32", EntryPoint = "GetMessageW")]
    public static partial int GetMessage(Message* message, nint window, uint min, uint max);

    [LibraryImport("user32", EntryPoint = "DispatchMessageW")]
    public static partial nint DispatchMessage(Message* message);

    [LibraryImport("user32", EntryPoint = "PostMessageW")]
    public static partial int PostMessage(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32")]
    public static partial void PostQuitMessage(int exitCode);

    [LibraryImport("user32", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint RegisterWindowMessage(string name);

    [LibraryImport("user32")]
    public static partial nuint SetTimer(nint window, nuint id, uint milliseconds, nint callback);

    [LibraryImport("user32")]
    public static partial int KillTimer(nint window, nuint id);

    [LibraryImport("user32")]
    public static partial uint GetDoubleClickTime();

    [LibraryImport("user32")]
    public static partial int SetForegroundWindow(nint window);

    [LibraryImport("user32")]
    public static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32")]
    public static partial int GetSystemMetricsForDpi(int index, uint dpi);

    [LibraryImport("user32")]
    public static partial nint CreatePopupMenu();

    [LibraryImport("user32", EntryPoint = "AppendMenuW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int AppendMenu(nint menu, uint flags, nuint id, string? text);

    [LibraryImport("user32")]
    public static partial int DestroyMenu(nint menu);

    [LibraryImport("user32")]
    public static partial uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint area);

    [LibraryImport("user32")]
    public static partial nint CreateIconFromResourceEx(byte* bits, uint length, int isIcon, uint version,
        int width, int height, uint flags);

    [LibraryImport("user32")]
    public static partial int DestroyIcon(nint icon);

    [LibraryImport("shell32", EntryPoint = "Shell_NotifyIconW")]
    public static partial int ShellNotifyIcon(uint message, NotifyIconData* data);

    [LibraryImport("kernel32", EntryPoint = "GetModuleHandleW")]
    public static partial nint GetModuleHandle(nint name);

    [LibraryImport("kernel32", EntryPoint = "LoadLibraryExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint LoadLibrary(string name, nint file, uint flags);

    [LibraryImport("kernel32")]
    private static partial nint GetProcAddress(nint module, nint nameOrOrdinal);

    public static void SetMenuTheme(bool light)
    {
        const uint searchSystem32 = 0x800;
        const int forceDark = 2, forceLight = 3;

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362))
        {
            return;
        }

        var uxtheme = LoadLibrary("uxtheme.dll", 0, searchSystem32);
        var setPreferredAppMode = (delegate* unmanaged<int, int>)GetProcAddress(uxtheme, 135);
        var flushMenuThemes = (delegate* unmanaged<void>)GetProcAddress(uxtheme, 136);
        if (setPreferredAppMode != null && flushMenuThemes != null)
        {
            setPreferredAppMode(light ? forceLight : forceDark);
            flushMenuThemes();
        }
    }
}
