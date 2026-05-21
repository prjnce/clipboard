using ClipboardHistory.Models;

namespace ClipboardHistory.Models;

public sealed class AppSettings
{
    public string Language { get; set; } = "vi";
    public string Hotkey { get; set; } = "Ctrl+Shift+V";
    public int RetentionLimit { get; set; } = 100;
    public int AutoDeleteDays { get; set; } = 30;
    public bool StartWithWindows { get; set; }
    public PasteMode PasteMode { get; set; } = PasteMode.CopyAndPaste;
    public bool CapturePaused { get; set; }
    public bool SkipSensitivePatterns { get; set; }
    public bool EnableLogging { get; set; }
    public string ExcludedProcesses { get; set; } = string.Empty;
    public string ExcludedWindowTitles { get; set; } = string.Empty;
}
