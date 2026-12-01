using Microsoft.Win32;

namespace NEXTimer.Services;

/// <summary>Adds/removes the app from HKCU\...\CurrentVersion\Run (no admin rights needed).</summary>
public static class StartupManager
{
    private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NEXTimer";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null) return;

            if (!enabled)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                return;
            }

            var executable = Environment.ProcessPath;
            if (string.IsNullOrEmpty(executable)) return;

            key.SetValue(ValueName, $"\"{executable}\" --startup");
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Could not update the Run registry key", ex);
        }
    }

    /// <summary>Brings the registry in line with the stored setting without throwing.</summary>
    public static void Sync(bool enabled)
    {
        if (enabled != IsEnabled()) SetEnabled(enabled);
    }
}
