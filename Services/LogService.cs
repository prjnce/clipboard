namespace ClipboardHistory.Services;

public static class LogService
{
    private static readonly object Sync = new();
    private static bool _enabled;

    public static void Configure(bool enabled)
    {
        _enabled = enabled;
    }

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception ex) => Write("ERROR", $"{message} | {ex}");

    public static string CurrentLogPath
    {
        get
        {
            var logDir = Path.Combine(AppPaths.DataDirectory, "logs");
            return Path.Combine(logDir, $"clipboard-{DateTime.Now:yyyyMMdd}.log");
        }
    }

    private static void Write(string level, string message)
    {
        try
        {
            if (!_enabled)
            {
                return;
            }

            AppPaths.EnsureCreated();
            Directory.CreateDirectory(Path.GetDirectoryName(CurrentLogPath)!);
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
            lock (Sync)
            {
                File.AppendAllText(CurrentLogPath, line);
            }
        }
        catch
        {
            // Logging must never crash the clipboard app.
        }
    }
}
