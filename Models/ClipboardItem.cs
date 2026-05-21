namespace ClipboardHistory.Models;

public sealed class ClipboardItem
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public ClipboardKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Text { get; set; }
    public string? Html { get; set; }
    public byte[]? ImageBytes { get; set; }
    public string PreviewText { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public bool IsPinned { get; set; }
    public int DisplayIndex { get; set; }
}
