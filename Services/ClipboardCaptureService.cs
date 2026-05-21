using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public sealed class ClipboardCaptureService : IDisposable
{
    private static readonly Regex SensitivePattern = new(
        @"(?i)(-----BEGIN (RSA |OPENSSH |EC |DSA )?PRIVATE KEY-----|ghp_[a-z0-9]{30,}|github_pat_[a-z0-9_]{30,}|sk-[a-z0-9]{20,}|eyJ[a-z0-9_-]{20,}\.[a-z0-9_-]{20,}\.[a-z0-9_-]{10,}|password\s*[:=]|api[_-]?key\s*[:=]|secret\s*[:=]|token\s*[:=])",
        RegexOptions.Compiled);
    private readonly NativeMessageWindow _messageWindow;
    private readonly ClipboardRepository _repository;
    private readonly SettingsService _settings;
    private bool _isRestoring;
    private int _pendingCaptureVersion;

    public ClipboardCaptureService(
        NativeMessageWindow messageWindow,
        ClipboardRepository repository,
        SettingsService settings)
    {
        _messageWindow = messageWindow;
        _repository = repository;
        _settings = settings;
        _messageWindow.ClipboardUpdated += OnClipboardUpdated;
    }

    public event EventHandler? HistoryChanged;
    public event EventHandler<string>? CaptureFailed;

    public void Start()
    {
        if (!NativeMethods.AddClipboardFormatListener(_messageWindow.Handle))
        {
            CaptureFailed?.Invoke(this, "Không đăng ký được clipboard listener.");
        }
    }

    public void MarkInternalClipboardUpdate()
    {
        _isRestoring = true;
    }

    private void OnClipboardUpdated(object? sender, EventArgs e)
    {
        if (_isRestoring)
        {
            _isRestoring = false;
            return;
        }

        if (_settings.Current.CapturePaused)
        {
            return;
        }

        if (ShouldSkipActiveWindow())
        {
            return;
        }

        ScheduleCapture();
    }

    private void ScheduleCapture()
    {
        var version = ++_pendingCaptureVersion;
        TryCaptureWithRetry(version, 1);
    }

    private void TryCaptureWithRetry(int version, int attempt)
    {
        System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            if (version != _pendingCaptureVersion)
            {
                return;
            }

            try
            {
                var item = ReadCurrentClipboard();
                if (item is null || item.Hash == _repository.GetLatestHash())
                {
                    return;
                }

                if (_settings.Current.SkipSensitivePatterns && LooksSensitive(item))
                {
                    return;
                }

                _repository.Add(item, _settings.Current.RetentionLimit, _settings.Current.AutoDeleteDays);
                HistoryChanged?.Invoke(this, EventArgs.Empty);
            }
            catch
            {
                if (attempt < 5)
                {
                    var timer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(120 * attempt)
                    };
                    timer.Tick += (_, _) =>
                    {
                        timer.Stop();
                        TryCaptureWithRetry(version, attempt + 1);
                    };
                    timer.Start();
                }
                else
                {
                    CaptureFailed?.Invoke(this, "Clipboard đang bị ứng dụng khác khóa nên chưa lưu được lần copy này.");
                }
            }
        }, DispatcherPriority.Background);
    }

    private bool ShouldSkipActiveWindow()
    {
        var active = WindowInfoService.GetActiveWindow();
        return MatchesAny(active.ProcessName, _settings.Current.ExcludedProcesses)
            || MatchesAny(active.Title, _settings.Current.ExcludedWindowTitles);
    }

    private static bool MatchesAny(string value, string patterns)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(patterns))
        {
            return false;
        }

        return patterns
            .Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(pattern => value.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    private static bool LooksSensitive(ClipboardItem item)
    {
        var value = $"{item.Title}\n{item.Text}\n{item.PreviewText}";
        return SensitivePattern.IsMatch(value);
    }

    private static ClipboardItem? ReadCurrentClipboard()
    {
        if (System.Windows.Clipboard.ContainsImage())
        {
            var image = System.Windows.Clipboard.GetImage();
            if (image is null)
            {
                return null;
            }

            var bytes = EncodePng(image);
            return new ClipboardItem
            {
                CreatedAt = DateTime.Now,
                Kind = ClipboardKind.Image,
                ImageBytes = bytes,
                PreviewText = "[Ảnh]",
                Hash = ComputeHash(bytes)
            };
        }

        var text = System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : null;
        var html = System.Windows.Clipboard.ContainsData(System.Windows.DataFormats.Html) ? System.Windows.Clipboard.GetData(System.Windows.DataFormats.Html) as string : null;
        if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var kind = string.IsNullOrWhiteSpace(html) ? ClipboardKind.Text : ClipboardKind.Html;
        var preview = NormalizePreview(text ?? StripHtmlClipboardHeader(html ?? string.Empty));
        var hashSource = $"{kind}|{text}|{html}";
        return new ClipboardItem
        {
            CreatedAt = DateTime.Now,
            Kind = kind,
            Text = text,
            Html = html,
            PreviewText = preview,
            Hash = ComputeHash(Encoding.UTF8.GetBytes(hashSource))
        };
    }

    private static byte[] EncodePng(System.Windows.Media.Imaging.BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static string ComputeHash(byte[] bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static string NormalizePreview(string value)
    {
        var normalized = string.Join(" ", value.Split(default(string[]), StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= 240 ? normalized : normalized[..240] + "...";
    }

    private static string StripHtmlClipboardHeader(string html)
    {
        var fragmentStart = html.IndexOf("<!--StartFragment-->", StringComparison.OrdinalIgnoreCase);
        var fragmentEnd = html.IndexOf("<!--EndFragment-->", StringComparison.OrdinalIgnoreCase);
        if (fragmentStart >= 0 && fragmentEnd > fragmentStart)
        {
            fragmentStart += "<!--StartFragment-->".Length;
            return html[fragmentStart..fragmentEnd];
        }

        return html;
    }

    public void Dispose()
    {
        NativeMethods.RemoveClipboardFormatListener(_messageWindow.Handle);
        _messageWindow.ClipboardUpdated -= OnClipboardUpdated;
    }
}
