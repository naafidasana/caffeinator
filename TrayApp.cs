using System.Buffers.Binary;
using System.Runtime.InteropServices;
using static Caffeinator.Native;

namespace Caffeinator;

internal static unsafe class TrayApp
{
    private const string AppName = "Caffeinator";
    private const uint TrayMessage = WM_APP + 1;
    private const nuint CountdownTimer = 1, AddIconTimer = 2;

    private const uint Toggle = 1, Display = 2, Login = 3, Quit = 4, FirstDuration = 100;

    private static readonly (string Text, int Minutes)[] Durations =
    [
        ("Indefinitely", 0),
        ("15 minutes", 15),
        ("30 minutes", 30),
        ("1 hour", 60),
        ("2 hours", 120),
        ("4 hours", 240),
        ("8 hours", 480),
    ];

    private static AwakeService _awake = null!;
    private static nint _window;
    private static nint _icon;
    private static uint _taskbarCreated;
    private static long _lastSelect = long.MinValue / 2;

    private static int DurationMinutes => (int)(_awake.Duration?.TotalMinutes ?? 0);

    private static string Status =>
        !_awake.IsAwake ? "Sleep allowed"
        : _awake.Remaining is { } remaining ? $"Awake for {Format(remaining)}"
        : "Awake indefinitely";

    public static void Run()
    {
        var saved = Settings.DurationMinutes;
        var known = Array.Exists(Durations, d => d.Minutes == saved);
        _awake = new AwakeService(ToDuration(known ? saved : 0), Settings.KeepDisplayOn);
        _awake.Changed += OnChanged;

        _taskbarCreated = RegisterWindowMessage("TaskbarCreated");

        var instance = GetModuleHandle(0);
        fixed (char* className = AppName)
        {
            var windowClass = new WindowClass
            {
                Size = (uint)sizeof(WindowClass),
                WndProc = &WndProc,
                Instance = instance,
                ClassName = className,
            };
            RegisterClass(&windowClass);
        }
        _window = CreateWindow(WS_EX_TOOLWINDOW, AppName, AppName, 0, 0, 0, 0, 0, 0, 0, instance, 0);

        SetMenuTheme(Settings.IsLightTheme);
        _icon = LoadTrayIcon();
        AddTrayIcon();

        Message message;
        while (GetMessage(&message, 0, 0, 0) > 0)
        {
            DispatchMessage(&message);
        }
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint window, uint message, nuint wParam, nint lParam)
    {
        switch (message)
        {
            case TrayMessage:
                OnTrayMessage((uint)lParam & 0xFFFF, (short)wParam, (short)(wParam >> 16));
                return 0;

            case WM_TIMER when wParam == AddIconTimer:
                AddTrayIcon();
                return 0;

            case WM_TIMER:
            case WM_POWERBROADCAST:
            case WM_TIMECHANGE:
                _awake.Tick();
                ScheduleCountdown();
                UpdateTrayIcon();
                return message == WM_POWERBROADCAST ? 1 : 0;

            case WM_SETTINGCHANGE:
            case WM_DPICHANGED:
                SetMenuTheme(Settings.IsLightTheme);
                RefreshIcon();
                return 0;

            case WM_DESTROY:
                _awake.Stop();
                var data = NewIconData(0);
                ShellNotifyIcon(NIM_DELETE, &data);
                PostQuitMessage(0);
                return 0;
        }

        if (message == _taskbarCreated && message != 0)
        {
            AddTrayIcon();
            return 0;
        }
        return DefWindowProc(window, message, wParam, lParam);
    }

    private static void OnTrayMessage(uint trayEvent, int x, int y)
    {
        switch (trayEvent)
        {
            case NIN_SELECT or NIN_KEYSELECT:
                var now = Environment.TickCount64;
                if (now - _lastSelect > GetDoubleClickTime())
                {
                    _lastSelect = now;
                    Check(_awake.Toggle());
                }
                break;

            case WM_CONTEXTMENU:
                ShowMenu(x, y);
                break;
        }
    }

    private static void ShowMenu(int x, int y)
    {
        var durations = CreatePopupMenu();
        for (var i = 0; i < Durations.Length; i++)
        {
            Add(durations, FirstDuration + (uint)i, Durations[i].Text, Durations[i].Minutes == DurationMinutes);
        }

        var menu = CreatePopupMenu();
        AppendMenu(menu, MF_GRAYED, 0, Status);
        AppendMenu(menu, MF_SEPARATOR, 0, null);
        Add(menu, Toggle, "Caffeinate", _awake.IsAwake);
        AppendMenu(menu, MF_POPUP, (nuint)durations, "Caffeinate for");
        Add(menu, Display, "Keep display on", _awake.KeepDisplayOn);
        AppendMenu(menu, MF_SEPARATOR, 0, null);
        Add(menu, Login, "Start at login", Settings.StartAtLogin);
        Add(menu, Quit, $"Quit {AppName}", false);

        SetForegroundWindow(_window);
        var command = TrackPopupMenuEx(menu, TPM_RIGHTBUTTON | TPM_RETURNCMD, x, y, _window, 0);
        PostMessage(_window, WM_NULL, 0, 0);
        DestroyMenu(menu);

        switch (command)
        {
            case Toggle:
                Check(_awake.Toggle());
                break;
            case Display:
                Check(_awake.SetKeepDisplayOn(!_awake.KeepDisplayOn));
                break;
            case Login:
                Check(Settings.SetStartAtLogin(!Settings.StartAtLogin));
                break;
            case Quit:
                DestroyWindow(_window);
                break;
            case >= FirstDuration:
                Check(_awake.Start(ToDuration(Durations[command - FirstDuration].Minutes)));
                break;
        }
    }

    private static void Add(nint menu, uint id, string text, bool isChecked) =>
        AppendMenu(menu, isChecked ? MF_CHECKED : 0, id, text);

    private static void OnChanged()
    {
        Settings.Save(DurationMinutes, _awake.KeepDisplayOn);
        ScheduleCountdown();
        RefreshIcon();
    }

    private static void ScheduleCountdown()
    {
        if (_awake.Remaining is { } remaining)
        {
            var untilNextMinute = Math.Max(0, remaining.TotalMilliseconds) % 60_000;
            SetTimer(_window, CountdownTimer, (uint)untilNextMinute + 20, 0);
        }
        else
        {
            KillTimer(_window, CountdownTimer);
        }
    }

    private static void RefreshIcon()
    {
        var old = _icon;
        _icon = LoadTrayIcon();
        UpdateTrayIcon();
        DestroyIcon(old);
    }

    private static void AddTrayIcon()
    {
        var data = NewIconData(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        if (ShellNotifyIcon(NIM_ADD, &data) != 0)
        {
            ShellNotifyIcon(NIM_SETVERSION, &data);
            KillTimer(_window, AddIconTimer);
        }
        else
        {
            SetTimer(_window, AddIconTimer, 2000, 0);
        }
    }

    private static void UpdateTrayIcon()
    {
        var data = NewIconData(NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        ShellNotifyIcon(NIM_MODIFY, &data);
    }

    private static void Check(bool succeeded)
    {
        if (!succeeded)
        {
            var data = NewIconData(NIF_INFO);
            data.InfoFlags = NIIF_ERROR;
            AppName.CopyTo(new Span<char>(data.InfoTitle, 63));
            "Windows refused the request, so your setting has not changed.".CopyTo(new Span<char>(data.Info, 255));
            ShellNotifyIcon(NIM_MODIFY, &data);
        }
    }

    private static NotifyIconData NewIconData(uint flags)
    {
        var data = new NotifyIconData
        {
            Size = (uint)sizeof(NotifyIconData),
            Window = _window,
            Id = 1,
            Flags = flags,
            CallbackMessage = TrayMessage,
            Icon = _icon,
            Version = NOTIFYICON_VERSION_4,
        };
        $"{AppName}: {Status}".CopyTo(new Span<char>(data.Tip, 127));
        return data;
    }

    private static nint LoadTrayIcon()
    {
        var name = $"tray-{(_awake.IsAwake ? "on" : "off")}-{(Settings.IsLightTheme ? "light" : "dark")}.ico";
        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream(name)!;
        var ico = new byte[stream.Length];
        stream.ReadExactly(ico);

        var size = GetSystemMetricsForDpi(SM_CXSMICON, GetDpiForWindow(_window));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        var entry = 6;
        while (ico[entry] < size && entry < 6 + 16 * (count - 1))
        {
            entry += 16;
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entry + 8));
        var offset = BinaryPrimitives.ReadInt32LittleEndian(ico.AsSpan(entry + 12));
        fixed (byte* bits = &ico[offset])
        {
            return CreateIconFromResourceEx(bits, length, 1, 0x00030000, size, size, 0);
        }
    }

    private static TimeSpan? ToDuration(int minutes) => minutes == 0 ? null : TimeSpan.FromMinutes(minutes);

    private static string Format(TimeSpan time)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(time.TotalMinutes));
        return minutes < 60 ? $"{minutes} min"
            : minutes % 60 == 0 ? $"{minutes / 60} h"
            : $"{minutes / 60} h {minutes % 60} min";
    }
}
