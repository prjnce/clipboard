namespace ClipboardHistory.Models;

public sealed class ClipboardBackup
{
    public int Version { get; set; } = 1;
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public List<ClipboardItem> Items { get; set; } = new();
}
