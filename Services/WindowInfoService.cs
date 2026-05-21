using System.Diagnostics;
using System.Text;

namespace ClipboardHistory.Services;

public sealed record ActiveWindowInfo(string ProcessName, string Title);

public static class WindowInfoService
{
    public static ActiveWindowInfo GetActiveWindow()
    {
        var handle = NativeMethods.GetForegroundWindow();
        if (handle == IntPtr.Zero)
        {
            return new ActiveWindowInfo(string.Empty, string.Empty);
        }

        var titleBuffer = new StringBuilder(512);
        NativeMethods.GetWindowText(handle, titleBuffer, titleBuffer.Capacity);
        NativeMethods.GetWindowThreadProcessId(handle, out var processId);

        var processName = string.Empty;
        try
        {
            processName = Process.GetProcessById((int)processId).ProcessName;
        }
        catch
        {
            // Some system windows may not expose process information.
        }

        return new ActiveWindowInfo(processName, titleBuffer.ToString());
    }
}
