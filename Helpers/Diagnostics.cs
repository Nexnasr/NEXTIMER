using System.IO;

namespace NEXTimer.Helpers;

/// <summary>Very small rolling log: %LOCALAPPDATA%\NEXTimer\logs\app.log (best effort, never throws).</summary>
public static class Diagnostics
{
    private static readonly object Gate = new();

    private static string LogDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXTimer", "logs");

    public static void Log(string message)
        => Log(message, null);

    public static void Log(string message, Exception? error)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                var path = Path.Combine(LogDirectory, "app.log");

                // Keep the file small: rotate at ~256 KB.
                var info = new FileInfo(path);
                if (info.Exists && info.Length > 256 * 1024)
                    File.Move(path, path + ".1", overwrite: true);

                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}";
                if (error is not null) line += Environment.NewLine + error;

                File.AppendAllText(path, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never take the app down.
        }
    }
}
