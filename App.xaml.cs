using System.ComponentModel;
using System.Windows;
using ClipboardHistory.Models;
using ClipboardHistory.Services;
using Forms = System.Windows.Forms;

namespace ClipboardHistory;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "ClipboardHistory.FrankNguyen.SingleInstance";
    private const string OpenHistoryEventName = "ClipboardHistory.FrankNguyen.OpenHistory";
    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _openHistoryEvent;
    private Thread? _openHistorySignalThread;
    private SettingsService _settings = null!;
    private ClipboardRepository _repository = null!;
    private StartupService _startupService = null!;
    private NativeMessageWindow _messageWindow = null!;
    private HotkeyService _hotkeyService = null!;
    private ClipboardCaptureService _captureService = null!;
    private ClipboardRestoreService _restoreService = null!;
    private MainWindow _mainWindow = null!;
    private Forms.NotifyIcon _notifyIcon = null!;
    private IntPtr _lastExternalForegroundWindow;
    private IntPtr _lastExternalFocusWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out var createdNew);
        _openHistoryEvent = new EventWaitHandle(false, EventResetMode.AutoReset, OpenHistoryEventName);
        if (!createdNew)
        {
            _openHistoryEvent.Set();
            Shutdown();
            return;
        }

        _settings = new SettingsService();
        _settings.Load();
        LocalizationService.SetLanguage(_settings.Current.Language);
        LogService.Configure(_settings.Current.EnableLogging);
        LogService.Info("App starting");

        _repository = new ClipboardRepository();
        _repository.Initialize();

        _startupService = new StartupService();
        _messageWindow = new NativeMessageWindow();

        _captureService = new ClipboardCaptureService(_messageWindow, _repository, _settings);
        _restoreService = new ClipboardRestoreService(_captureService);
        _hotkeyService = new HotkeyService(_messageWindow);
        _hotkeyService.OpenHistoryRequested += (_, _) => OpenHistory();

        _mainWindow = new MainWindow(_repository, _settings, _restoreService, OpenSettings);
        MainWindow = _mainWindow;

        _captureService.HistoryChanged += (_, _) =>
        {
            _notifyIcon.Text = "Clipboard History";
            if (_mainWindow.IsVisible)
            {
                _mainWindow.RefreshItems();
            }
        };
        _captureService.CaptureFailed += (_, message) =>
        {
            _notifyIcon.ShowBalloonTip(2500, "Clipboard History", message, Forms.ToolTipIcon.Warning);
        };

        CreateTrayIcon();
        ApplySettings(_settings.Current, showErrors: true);
        _repository.Cleanup(_settings.Current.RetentionLimit, _settings.Current.AutoDeleteDays);
        StartOpenHistorySignalListener();
        _captureService.Start();
        _notifyIcon.ShowBalloonTip(
            3500,
            LocalizationService.T("app_running_title"),
            LocalizationService.Format("app_running_message", _settings.Current.Hotkey),
            Forms.ToolTipIcon.Info);
    }

    private void StartOpenHistorySignalListener()
    {
        if (_openHistoryEvent is null)
        {
            return;
        }

        _openHistorySignalThread = new Thread(() =>
        {
            while (_openHistoryEvent.WaitOne())
            {
                Dispatcher.Invoke(OpenHistory);
            }
        })
        {
            IsBackground = true,
            Name = "ClipboardHistoryOpenSignal"
        };
        _openHistorySignalThread.Start();
    }

    private void CreateTrayIcon()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "Clipboard History",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip()
        };

        _notifyIcon.DoubleClick += (_, _) => OpenHistory();
        RebuildTrayMenu();
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        var resourceInfo = GetResourceStream(new Uri("Images/icon.ico", UriKind.Relative));
        if (resourceInfo?.Stream is null)
        {
            return Environment.ProcessPath is { } processPath
                ? System.Drawing.Icon.ExtractAssociatedIcon(processPath) ?? System.Drawing.SystemIcons.Application
                : System.Drawing.SystemIcons.Application;
        }

        return new System.Drawing.Icon(resourceInfo.Stream);
    }

    private void RebuildTrayMenu()
    {
        var menu = _notifyIcon.ContextMenuStrip!;
        menu.Items.Clear();
        menu.Items.Add(CreateTrayMenuItem("Images/history.png", LocalizationService.Format("tray_open", _settings.Current.Hotkey), (_, _) => OpenHistory()));
        menu.Items.Add(CreateTrayMenuItem(
            "Images/pause.png",
            _settings.Current.CapturePaused ? LocalizationService.T("tray_resume") : LocalizationService.T("tray_pause"),
            (_, _) =>
            {
                _settings.Current.CapturePaused = !_settings.Current.CapturePaused;
                _settings.Save();
                RebuildTrayMenu();
            }));
        menu.Items.Add(CreateTrayMenuItem("Images/setting.png", LocalizationService.T("tray_settings"), (_, _) => OpenSettings()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(CreateTrayMenuItem("Images/exit.png", LocalizationService.T("tray_exit"), (_, _) => ExitApplication()));
    }

    private static Forms.ToolStripMenuItem CreateTrayMenuItem(string iconPath, string text, EventHandler onClick)
    {
        return new Forms.ToolStripMenuItem(text, LoadTrayMenuImage(iconPath), onClick);
    }

    private static System.Drawing.Image? LoadTrayMenuImage(string iconPath)
    {
        var resourceInfo = GetResourceStream(new Uri(iconPath, UriKind.Relative));
        if (resourceInfo?.Stream is null)
        {
            return null;
        }

        using var stream = resourceInfo.Stream;
        return new System.Drawing.Bitmap(stream);
    }

    private void OpenHistory()
    {
        var foreground = NativeMethods.GetForegroundWindow();
        Dispatcher.Invoke(() =>
        {
            if (foreground != IntPtr.Zero && !_mainWindow.IsWindowInHistoryApp(foreground))
            {
                _lastExternalForegroundWindow = foreground;
                _lastExternalFocusWindow = NativeMethods.GetFocusedControlForWindow(foreground);
                var active = WindowInfoService.GetActiveWindow();
                LogService.Info($"OpenHistory target hwnd=0x{foreground.ToInt64():X} focus=0x{_lastExternalFocusWindow.ToInt64():X} process='{active.ProcessName}' title='{active.Title}'");
            }
            else
            {
                LogService.Warn($"OpenHistory ignored foreground hwnd=0x{foreground.ToInt64():X}");
            }

            _mainWindow.ShowHistory(_lastExternalForegroundWindow, _lastExternalFocusWindow);
        });
    }

    private void OpenSettings()
    {
        var window = new SettingsWindow(_settings, _startupService, updated => ApplySettings(updated, showErrors: false))
        {
            Owner = _mainWindow.IsVisible ? _mainWindow : null
        };
        window.ShowDialog();
        _mainWindow.ApplyLanguage();
        RebuildTrayMenu();
    }

    private void ApplySettings(AppSettings updated, bool showErrors)
    {
        var previousHotkey = _settings.Current.Hotkey;
        var previous = _settings.Current;

        try
        {
            _hotkeyService.Register(updated.Hotkey);
            _startupService.SetEnabled(updated.StartWithWindows);

            previous.Language = updated.Language;
            LocalizationService.SetLanguage(updated.Language);
            previous.Hotkey = updated.Hotkey;
            previous.RetentionLimit = updated.RetentionLimit;
            previous.AutoDeleteDays = updated.AutoDeleteDays;
            previous.PasteMode = updated.PasteMode;
            previous.StartWithWindows = updated.StartWithWindows;
            previous.CapturePaused = updated.CapturePaused;
            previous.SkipSensitivePatterns = updated.SkipSensitivePatterns;
            previous.EnableLogging = updated.EnableLogging;
            previous.ExcludedProcesses = updated.ExcludedProcesses;
            previous.ExcludedWindowTitles = updated.ExcludedWindowTitles;
            LogService.Configure(updated.EnableLogging);
            _settings.Save();
            _repository.Cleanup(previous.RetentionLimit, previous.AutoDeleteDays);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            if (!string.Equals(previousHotkey, updated.Hotkey, StringComparison.OrdinalIgnoreCase))
            {
                _hotkeyService.Register(previousHotkey);
            }

            if (showErrors)
            {
                _notifyIcon.ShowBalloonTip(3000, "Clipboard History", ex.Message, Forms.ToolTipIcon.Warning);
                return;
            }

            throw;
        }
    }

    private void ExitApplication()
    {
        LogService.Info("App exiting");
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _hotkeyService.Dispose();
        _captureService.Dispose();
        _messageWindow.Dispose();
        _openHistoryEvent?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }
}
