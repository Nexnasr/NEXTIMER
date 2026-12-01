using System.Text.Json;
using NEXTimer.Models;

namespace NEXTimer.Services;

/// <summary>Reads/writes settings.json and owns the data folder layout.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string RootDirectory { get; }
    public string CacheDirectory { get; }
    public string SettingsPath { get; }

    public SettingsStore()
    {
        RootDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXTimer");
        CacheDirectory = Path.Combine(RootDirectory, "cache");
        SettingsPath = Path.Combine(RootDirectory, "settings.json");

        try
        {
            Directory.CreateDirectory(CacheDirectory);
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Could not create data directory", ex);
        }
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new AppSettings();

            var json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();

            // Files written before the theme engine have no Theme key and used the audio-era modes
            // (0 = Adhan, 1 = Silent, 2 = Off). Anything except "off" is now a silent visual alert.
            if (!json.Contains("\"Theme\"", StringComparison.Ordinal))
                settings.Mode = (int)settings.Mode == 2 ? AlertMode.Off : AlertMode.Visual;

            return settings;
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Could not read settings.json, using defaults", ex);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception ex)
        {
            Helpers.Diagnostics.Log("Could not save settings.json", ex);
        }
    }
}
