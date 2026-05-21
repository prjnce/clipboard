using System.ComponentModel;
using System.Windows.Input;

namespace ClipboardHistory.Services;

public sealed class HotkeyService : IDisposable
{
    private const int OpenHistoryHotkeyId = 100;
    private readonly NativeMessageWindow _messageWindow;
    private bool _registered;

    public HotkeyService(NativeMessageWindow messageWindow)
    {
        _messageWindow = messageWindow;
        _messageWindow.HotkeyPressed += OnHotkeyPressed;
    }

    public event EventHandler? OpenHistoryRequested;

    public void Register(string hotkeyText)
    {
        Unregister();

        if (!TryParse(hotkeyText, out var modifiers, out var key))
        {
            throw new InvalidOperationException("Hotkey không hợp lệ.");
        }

        var vk = NativeMethods.KeyToVirtualKey(key);
        if (!NativeMethods.RegisterHotKey(_messageWindow.Handle, OpenHistoryHotkeyId, modifiers, vk))
        {
            throw new Win32Exception("Hotkey đã được ứng dụng khác sử dụng.");
        }

        _registered = true;
    }

    public void Unregister()
    {
        if (!_registered)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(_messageWindow.Handle, OpenHistoryHotkeyId);
        _registered = false;
    }

    public static bool TryParse(string hotkeyText, out uint modifiers, out Key key)
    {
        modifiers = 0;
        key = Key.None;

        if (string.IsNullOrWhiteSpace(hotkeyText))
        {
            return false;
        }

        var parts = hotkeyText.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= NativeMethods.ModControl;
                    break;
                case "SHIFT":
                    modifiers |= NativeMethods.ModShift;
                    break;
                case "ALT":
                    modifiers |= NativeMethods.ModAlt;
                    break;
                case "WIN":
                case "WINDOWS":
                    modifiers |= NativeMethods.ModWin;
                    break;
                default:
                    if (!Enum.TryParse(part, true, out key))
                    {
                        return false;
                    }
                    break;
            }
        }

        return modifiers != 0 && key != Key.None;
    }

    private void OnHotkeyPressed(object? sender, int hotkeyId)
    {
        if (hotkeyId == OpenHistoryHotkeyId)
        {
            LogService.Info($"Hotkey pressed id={hotkeyId}");
            OpenHistoryRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        Unregister();
        _messageWindow.HotkeyPressed -= OnHotkeyPressed;
    }
}
