using System.Windows.Interop;

namespace ClipboardHistory.Services;

public sealed class NativeMessageWindow : IDisposable
{
    private readonly HwndSource _source;

    public NativeMessageWindow()
    {
        var parameters = new HwndSourceParameters("ClipboardHistoryMessageWindow")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public event EventHandler? ClipboardUpdated;
    public event EventHandler<int>? HotkeyPressed;

    public IntPtr Handle => _source.Handle;

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmClipboardUpdate)
        {
            ClipboardUpdated?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        else if (msg == NativeMethods.WmHotkey)
        {
            HotkeyPressed?.Invoke(this, wParam.ToInt32());
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
