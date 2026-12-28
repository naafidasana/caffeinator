using System.Security;
using Microsoft.Win32;

namespace Caffeinator;

internal static class Settings
{
    private const string AppKey = @"Software\Caffeinator";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ThemeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string RunName = "Caffeinator";

    private static string RunCommand => $"\"{Environment.ProcessPath}\"";

    public static bool IsLightTheme => Read(ThemeKey, "SystemUsesLightTheme") is 1;

    public static int DurationMinutes => Read(AppKey, "DurationMinutes") is int minutes ? minutes : 0;

    public static bool KeepDisplayOn => Read(AppKey, "KeepDisplayOn") is not 0;

    public static bool StartAtLogin =>
        Read(RunKey, RunName) is string command
        && command.Equals(RunCommand, StringComparison.OrdinalIgnoreCase)
        && !(Read(ApprovedKey, RunName) is byte[] { Length: > 0 } state && (state[0] & 1) == 1);

    public static bool Save(int durationMinutes, bool keepDisplayOn) => Write(() =>
    {
        using var key = Registry.CurrentUser.CreateSubKey(AppKey);
        key.SetValue("DurationMinutes", durationMinutes);
        key.SetValue("KeepDisplayOn", keepDisplayOn ? 1 : 0);
    });

    public static bool SetStartAtLogin(bool enabled) => Write(() =>
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            run.SetValue(RunName, RunCommand);
        }
        else
        {
            run.DeleteValue(RunName, throwOnMissingValue: false);
        }

        using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
        approved?.DeleteValue(RunName, throwOnMissingValue: false);
    });

    private static object? Read(string path, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name);
    }

    private static bool Write(Action write)
    {
        try
        {
            write();
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }
    }
}
