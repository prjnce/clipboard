namespace ClipboardHistory.Services;

public static class AppPaths
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClipboardApp");

    public static string DatabasePath => Path.Combine(DataDirectory, "clipboard.db");

    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(DataDirectory);
    }
}
