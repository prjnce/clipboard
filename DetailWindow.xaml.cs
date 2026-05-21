using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using System.Windows.Media.Imaging;

namespace ClipboardHistory;

public partial class DetailWindow : Window
{
    public DetailWindow(ClipboardItem item)
    {
        InitializeComponent();
        Title = LocalizationService.T("detail_title");
        TitleText.Text = string.IsNullOrWhiteSpace(item.Title) ? LocalizationService.T("untitled") : item.Title;
        DateText.Text = item.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
        if (item.Kind == ClipboardKind.Image && item.ImageBytes is not null)
        {
            ImageContentHost.Visibility = Visibility.Visible;
            ImagePreview.Source = DecodeImage(item.ImageBytes);
        }
        else
        {
            TextContentHost.Visibility = Visibility.Visible;
            SetTextContent(item.Text ?? item.PreviewText);
        }

        TextContentBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(TextContentBox_ScrollChanged));
    }

    private void SetTextContent(string? text)
    {
        var content = text ?? string.Empty;
        TextContentBox.Text = content;
        LineNumberText.Text = BuildLineNumbers(content);
    }

    private static string BuildLineNumbers(string text)
    {
        var lineCount = text.Count(c => c == '\n') + 1;
        return string.Join(Environment.NewLine, Enumerable.Range(1, lineCount));
    }

    private void TextContentBox_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        LineNumberScrollViewer.ScrollToVerticalOffset(e.VerticalOffset);
    }

    private static BitmapSource DecodeImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
