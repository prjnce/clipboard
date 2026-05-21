using System.Windows;
using System.Windows.Input;
using ClipboardHistory.Services;

namespace ClipboardHistory;

public partial class TitleInputWindow : Window
{
    public TitleInputWindow(string currentTitle)
    {
        InitializeComponent();
        Title = LocalizationService.T("rename_title");
        TitleLabel.Text = LocalizationService.T("title_label");
        CancelButton.Content = LocalizationService.T("cancel");
        SaveButton.Content = LocalizationService.T("save");
        TitleBox.Text = currentTitle;
        Loaded += (_, _) =>
        {
            TitleBox.Focus();
            TitleBox.SelectAll();
        };
    }

    public string TitleValue => TitleBox.Text;

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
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
