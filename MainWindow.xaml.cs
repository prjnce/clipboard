using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using Microsoft.Win32;

namespace ClipboardHistory;

public partial class MainWindow : Window
{
    private readonly ClipboardRepository _repository;
    private readonly SettingsService _settings;
    private readonly ClipboardRestoreService _restoreService;
    private readonly Action _openSettings;
    private IntPtr _targetWindow;
    private IntPtr _targetFocusWindow;
    private bool _uiReady;

    public MainWindow(
        ClipboardRepository repository,
        SettingsService settings,
        ClipboardRestoreService restoreService,
        Action openSettings)
    {
        InitializeComponent();
        _repository = repository;
        _settings = settings;
        _restoreService = restoreService;
        _openSettings = openSettings;
        DataContext = this;
        _uiReady = true;
        ApplyLanguage();
    }

    public ObservableCollection<ClipboardItem> Items { get; } = new();

    public void ShowHistory(IntPtr targetWindow, IntPtr targetFocusWindow)
    {
        if (targetWindow != IntPtr.Zero && !IsWindowInHistoryApp(targetWindow))
        {
            _targetWindow = targetWindow;
            _targetFocusWindow = targetFocusWindow;
        }

        RefreshItems();
        HelpText.Text = LocalizationService.Format("main_help", _settings.Current.Hotkey);
        Show();
        WindowState = WindowState.Normal;
        Activate();
        if (Items.Count > 0)
        {
            HistoryList.SelectedIndex = Math.Max(0, HistoryList.SelectedIndex);
        }

        HistoryList.Focus();
    }

    public void RefreshItems()
    {
        if (!_uiReady)
        {
            return;
        }

        var selectedId = (HistoryList.SelectedItem as ClipboardItem)?.Id;
        Items.Clear();
        var displayIndex = 0;
        foreach (var item in _repository.GetRecent(SearchBox.Text, Math.Max(_settings.Current.RetentionLimit, 100), GetKindFilter(), PinnedOnlyBox.IsChecked == true))
        {
            item.DisplayIndex = displayIndex++;
            Items.Add(item);
        }

        if (selectedId is not null)
        {
            HistoryList.SelectedItem = Items.FirstOrDefault(x => x.Id == selectedId.Value);
        }

        if (Items.Count > 0 && HistoryList.SelectedItem is null)
        {
            HistoryList.SelectedIndex = 0;
        }

        UpdateSelectionControls();
        StatusText.Text = LocalizationService.Format("main_status", Items.Count);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_uiReady)
        {
            RefreshItems();
        }
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_uiReady)
        {
            RefreshItems();
        }
    }

    private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_uiReady)
        {
            UpdateSelectionControls();
        }
    }

    private void HistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        RestoreSelected();
    }

    private void HistoryList_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            RestoreSelected();
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            DeleteSelected();
            e.Handled = true;
        }
        else if (TryGetQuickPasteIndex(e.Key, out var index))
        {
            RestoreAt(index);
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (TryHandleContextShortcut(e))
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private void RenameTitleMenu_Click(object sender, RoutedEventArgs e)
    {
        RenameSelected();
    }

    private void PinMenu_Click(object sender, RoutedEventArgs e)
    {
        ToggleSelectedPin();
    }

    private void DetailMenu_Click(object sender, RoutedEventArgs e)
    {
        ShowSelectedDetail();
    }

    private void DeleteMenu_Click(object sender, RoutedEventArgs e)
    {
        DeleteSelected();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (System.Windows.MessageBox.Show(this, LocalizationService.T("confirm_clear"), LocalizationService.T("confirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _repository.Clear();
        RefreshItems();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Clipboard encrypted backup (*.clipbak)|*.clipbak",
            FileName = $"clipboard-backup-{DateTime.Now:yyyyMMdd-HHmm}.clipbak"
        };

        if (dialog.ShowDialog(this) == true)
        {
            _repository.ExportEncryptedBackup(dialog.FileName);
            StatusText.Text = LocalizationService.T("backup_exported");
        }
    }

    private void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Clipboard encrypted backup (*.clipbak)|*.clipbak"
        };

        if (dialog.ShowDialog(this) == true)
        {
            _repository.ImportEncryptedBackup(dialog.FileName, _settings.Current.RetentionLimit, _settings.Current.AutoDeleteDays);
            RefreshItems();
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _openSettings();
    }

    private void RestoreSelected()
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected)
        {
            return;
        }

        RestoreItem(selected);
    }

    public bool IsWindowInHistoryApp(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
        {
            return false;
        }

        var root = NativeMethods.GetAncestor(windowHandle, NativeMethods.GaRoot);
        return root == new System.Windows.Interop.WindowInteropHelper(this).Handle;
    }

    private void RestoreAt(int index)
    {
        if (index < 0 || index >= Items.Count)
        {
            return;
        }

        RestoreItem(Items[index]);
    }

    private void RestoreItem(ClipboardItem selected)
    {
        var item = _repository.GetById(selected.Id);
        if (item is null)
        {
            LogService.Warn($"RestoreItem failed: item id={selected.Id} not found");
            return;
        }

        LogService.Info($"RestoreItem id={item.Id} kind={item.Kind} target=0x{_targetWindow.ToInt64():X} focus=0x{_targetFocusWindow.ToInt64():X}");
        Keyboard.ClearFocus();
        FocusManager.SetFocusedElement(this, null);
        Hide();
        Dispatcher.InvokeAsync(
            () => _restoreService.Restore(item, _settings.Current.PasteMode, _targetWindow, _targetFocusWindow, forcePaste: true),
            DispatcherPriority.ApplicationIdle);
    }

    private void DeleteSelected()
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected)
        {
            return;
        }

        _repository.Delete(selected.Id);
        RefreshItems();
    }

    private bool TryHandleContextShortcut(System.Windows.Input.KeyEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt)
        {
            return false;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        switch (key)
        {
            case Key.R:
                RenameSelected();
                return true;
            case Key.P:
                SetSelectedPinned(true);
                return true;
            case Key.U:
                SetSelectedPinned(false);
                return true;
            case Key.D:
                ShowSelectedDetail();
                return true;
            default:
                return false;
        }
    }

    private void RenameSelected()
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected)
        {
            return;
        }

        var dialog = new TitleInputWindow(selected.Title) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _repository.UpdateTitle(selected.Id, dialog.TitleValue);
        RefreshItems();
    }

    private void ToggleSelectedPin()
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected)
        {
            return;
        }

        SetSelectedPinned(!selected.IsPinned);
    }

    private void SetSelectedPinned(bool isPinned)
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected || selected.IsPinned == isPinned)
        {
            return;
        }

        _repository.SetPinned(selected.Id, isPinned);
        RefreshItems();
    }

    private void ShowSelectedDetail()
    {
        if (HistoryList.SelectedItem is not ClipboardItem selected)
        {
            return;
        }

        var item = _repository.GetById(selected.Id);
        if (item is null)
        {
            return;
        }

        new DetailWindow(item) { Owner = this }.ShowDialog();
    }

    private void UpdateSelectionControls()
    {
        // Context-menu actions operate on the current selection; no toolbar state needed.
    }

    private ClipboardKind? GetKindFilter()
    {
        if (KindFilterBox.SelectedItem is not ComboBoxItem item || item.Tag is not string tag || tag == "All")
        {
            return null;
        }

        return Enum.TryParse<ClipboardKind>(tag, out var kind) ? kind : null;
    }

    private static bool TryGetQuickPasteIndex(Key key, out int index)
    {
        index = -1;
        if (key is >= Key.D1 and <= Key.D9)
        {
            index = key - Key.D1;
            return true;
        }

        if (key is >= Key.NumPad1 and <= Key.NumPad9)
        {
            index = key - Key.NumPad1;
            return true;
        }

        return false;
    }

    public void ApplyLanguage()
    {
        SetButtonContent(ExportButton, "Images/download.png", StripIconText(LocalizationService.T("main_export")));
        SetButtonContent(ImportButton, "Images/import.png", StripIconText(LocalizationService.T("main_import")));
        SetButtonContent(ClearButton, "Images/clear_all.png", StripIconText(LocalizationService.T("main_clear")));
        SetButtonContent(SettingsButton, "Images/setting.png", StripIconText(LocalizationService.T("main_settings")));
        SetMenuItemContent(RenameTitleMenuItem, "Images/rename.png", StripIconText(LocalizationService.T("menu_rename")));
        SetMenuItemContent(PinMenuItem, "Images/pin.png", StripIconText(LocalizationService.T("menu_pin")));
        SetMenuItemContent(DetailMenuItem, "Images/detail.png", StripIconText(LocalizationService.T("menu_detail")));
        SetMenuItemContent(DeleteMenuItem, "Images/remove.png", StripIconText(LocalizationService.T("menu_delete")));
        RenameTitleMenuItem.InputGestureText = "Alt+R";
        PinMenuItem.InputGestureText = "Alt+P / Alt+U";
        DetailMenuItem.InputGestureText = "Alt+D";
        HelpText.Text = LocalizationService.Format("main_help", _settings.Current.Hotkey);
        StatusText.Text = LocalizationService.Format("main_status", Items.Count);
    }

    private static void SetButtonContent(System.Windows.Controls.Button button, string iconPath, string text)
    {
        button.Content = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                CreateIcon(iconPath, 16),
                new TextBlock
                {
                    Text = text,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                }
            }
        };
    }

    private static void SetMenuItemContent(MenuItem menuItem, string iconPath, string text)
    {
        menuItem.Icon = CreateIcon(iconPath, 16);
        menuItem.Header = text;
    }

    private static System.Windows.Controls.Image CreateIcon(string path, double size)
    {
        return new System.Windows.Controls.Image
        {
            Source = new BitmapImage(new Uri(path, UriKind.Relative)),
            Width = size,
            Height = size,
            Stretch = System.Windows.Media.Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static string StripIconText(string text)
    {
        return text.StartsWith("[", StringComparison.Ordinal) && text.IndexOf("] ", StringComparison.Ordinal) is var endIndex and > 0
            ? text[(endIndex + 2)..]
            : text;
    }
}
