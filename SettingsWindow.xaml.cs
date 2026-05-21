using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClipboardHistory.Models;
using ClipboardHistory.Services;

namespace ClipboardHistory;

public partial class SettingsWindow : Window
{
    private static readonly Regex DigitsOnly = new("^[0-9]+$");
    private readonly SettingsService _settings;
    private readonly StartupService _startupService;
    private readonly Action<AppSettings> _applySettings;

    public SettingsWindow(SettingsService settings, StartupService startupService, Action<AppSettings> applySettings)
    {
        InitializeComponent();
        _settings = settings;
        _startupService = startupService;
        _applySettings = applySettings;
        LocalizationService.SetLanguage(_settings.Current.Language);
        ApplyLanguage();
        LoadSettings();
    }

    private void LoadSettings()
    {
        foreach (ComboBoxItem item in LanguageBox.Items)
        {
            if ((string)item.Tag == _settings.Current.Language)
            {
                LanguageBox.SelectedItem = item;
                break;
            }
        }

        HotkeyBox.Text = _settings.Current.Hotkey;
        RetentionBox.Text = _settings.Current.RetentionLimit.ToString();
        AutoDeleteDaysBox.Text = _settings.Current.AutoDeleteDays.ToString();
        StartWithWindowsBox.IsChecked = _settings.Current.StartWithWindows || _startupService.IsEnabled();
        CapturePausedBox.IsChecked = _settings.Current.CapturePaused;
        SkipSensitiveBox.IsChecked = _settings.Current.SkipSensitivePatterns;
        EnableLoggingBox.IsChecked = _settings.Current.EnableLogging;
        LogPathBox.Text = LogService.CurrentLogPath;
        ExcludedProcessesBox.Text = _settings.Current.ExcludedProcesses;
        ExcludedWindowTitlesBox.Text = _settings.Current.ExcludedWindowTitles;

        foreach (ComboBoxItem item in PasteModeBox.Items)
        {
            if ((string)item.Tag == _settings.Current.PasteMode.ToString())
            {
                PasteModeBox.SelectedItem = item;
                break;
            }
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!HotkeyService.TryParse(HotkeyBox.Text, out _, out _))
        {
            System.Windows.MessageBox.Show(this, LocalizationService.T("invalid_hotkey"), LocalizationService.T("settings_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(RetentionBox.Text, out var retentionLimit) || retentionLimit < 1)
        {
            System.Windows.MessageBox.Show(this, LocalizationService.T("invalid_retention"), LocalizationService.T("settings_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(AutoDeleteDaysBox.Text, out var autoDeleteDays) || autoDeleteDays < 0)
        {
            System.Windows.MessageBox.Show(this, LocalizationService.T("invalid_auto_delete"), LocalizationService.T("settings_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var pasteMode = PasteMode.CopyAndPaste;
        if (PasteModeBox.SelectedItem is ComboBoxItem selected && Enum.TryParse((string)selected.Tag, out PasteMode parsed))
        {
            pasteMode = parsed;
        }

        var updated = new AppSettings
        {
            Language = GetSelectedLanguage(),
            Hotkey = HotkeyBox.Text.Trim(),
            RetentionLimit = retentionLimit,
            AutoDeleteDays = autoDeleteDays,
            PasteMode = pasteMode,
            StartWithWindows = StartWithWindowsBox.IsChecked == true,
            CapturePaused = CapturePausedBox.IsChecked == true,
            SkipSensitivePatterns = SkipSensitiveBox.IsChecked == true,
            EnableLogging = EnableLoggingBox.IsChecked == true,
            ExcludedProcesses = ExcludedProcessesBox.Text,
            ExcludedWindowTitles = ExcludedWindowTitlesBox.Text
        };

        try
        {
            _applySettings(updated);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, LocalizationService.T("settings_save_error"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        LocalizationService.SetLanguage(GetSelectedLanguage());
        ApplyLanguage();
    }

    private void ResetHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        HotkeyBox.Text = "Ctrl+Shift+V";
    }

    private void HotkeyBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        HotkeyBox.SelectAll();
    }

    private void HotkeyBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
    }

    private void HotkeyBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            return;
        }

        var parts = new List<string>();
        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            parts.Add("Ctrl");
        }

        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            parts.Add("Shift");
        }

        if ((Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            parts.Add("Alt");
        }

        if ((Keyboard.Modifiers & ModifierKeys.Windows) == ModifierKeys.Windows)
        {
            parts.Add("Win");
        }

        if (parts.Count == 0)
        {
            return;
        }

        parts.Add(key.ToString());
        HotkeyBox.Text = string.Join("+", parts);
        MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }

    private void HotkeyBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = true;
    }

    private void HotkeyBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        e.CancelCommand();
    }

    private void NumberBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key is Key.Back or Key.Delete or Key.Tab or Key.Left or Key.Right or Key.Home or Key.End)
        {
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control
            && e.Key is Key.A or Key.C or Key.V or Key.X)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        e.Handled = !IsDigitKey(key);
    }

    private void NumberBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !DigitsOnly.IsMatch(e.Text);
    }

    private void NumberBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not System.Windows.Controls.TextBox textBox)
        {
            return;
        }

        var originalCaret = textBox.CaretIndex;
        var digits = new string(textBox.Text.Where(char.IsDigit).ToArray());
        if (textBox.Text == digits)
        {
            return;
        }

        textBox.Text = digits;
        textBox.CaretIndex = Math.Min(originalCaret, textBox.Text.Length);
    }

    private void NumberBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(System.Windows.DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        var text = e.DataObject.GetData(System.Windows.DataFormats.Text) as string;
        if (string.IsNullOrWhiteSpace(text) || !DigitsOnly.IsMatch(text))
        {
            e.CancelCommand();
        }
    }

    private static bool IsDigitKey(Key key)
    {
        return key is >= Key.D0 and <= Key.D9 or >= Key.NumPad0 and <= Key.NumPad9;
    }

    private string GetSelectedLanguage()
    {
        return LanguageBox.SelectedItem is ComboBoxItem item && item.Tag is string tag ? tag : "vi";
    }

    private void ApplyLanguage()
    {
        Title = LocalizationService.T("settings_title");
        SettingsTitleText.Text = LocalizationService.T("settings_title");
        LanguageLabel.Text = LocalizationService.T("language");
        HotkeyLabel.Text = LocalizationService.T("hotkey");
        RetentionLabel.Text = LocalizationService.T("retention");
        AutoDeleteLabel.Text = LocalizationService.T("auto_delete");
        PasteModeLabel.Text = LocalizationService.T("paste_mode");
        StartWithWindowsBox.Content = LocalizationService.T("start_windows");
        CapturePausedBox.Content = LocalizationService.T("pause_capture");
        SkipSensitiveBox.Content = LocalizationService.T("skip_sensitive");
        EnableLoggingBox.Content = LocalizationService.T("enable_logging");
        ExcludeProcessesLabel.Text = LocalizationService.T("exclude_processes");
        ExcludeTitlesLabel.Text = LocalizationService.T("exclude_titles");
        ResetHotkeyButton.Content = LocalizationService.T("reset_hotkey");
        CancelButton.Content = LocalizationService.T("cancel");
        SaveButton.Content = LocalizationService.T("save");
        CopyAndPasteItem.Content = "Copy + auto paste";
        CopyOnlyItem.Content = "Copy only";
    }
}
