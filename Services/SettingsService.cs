using System.Text.Json;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public sealed class SettingsService
{
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        AppPaths.EnsureCreated();
        if (!File.Exists(AppPaths.SettingsPath))
        {
            Save();
            return;
        }

        try
        {
            var json = File.ReadAllText(AppPaths.SettingsPath);
            Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            if (Current.RetentionLimit < 1)
            {
                Current.RetentionLimit = 100;
            }
        }
        catch
        {
            Current = new AppSettings();
        }
    }

    public void Save()
    {
        AppPaths.EnsureCreated();
        File.WriteAllText(AppPaths.SettingsPath, JsonSerializer.Serialize(Current, _jsonOptions));
    }
}
