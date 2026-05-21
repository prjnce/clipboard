using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using ClipboardHistory.Models;

namespace ClipboardHistory.Services;

public sealed class ClipboardRestoreService
{
    private readonly ClipboardCaptureService _captureService;

    public ClipboardRestoreService(ClipboardCaptureService captureService)
    {
        _captureService = captureService;
    }

    public void Restore(ClipboardItem item, PasteMode pasteMode, IntPtr targetWindow, IntPtr targetFocusWindow, bool forcePaste = false)
    {
        try
        {
            LogService.Info($"Restore start id={item.Id} kind={item.Kind} pasteMode={pasteMode} forcePaste={forcePaste} target=0x{targetWindow.ToInt64():X} focus=0x{targetFocusWindow.ToInt64():X}");
            _captureService.MarkInternalClipboardUpdate();

            if (item.Kind == ClipboardKind.Image && item.ImageBytes is not null)
            {
                System.Windows.Clipboard.SetImage(DecodeImage(item.ImageBytes));
                LogService.Info("Clipboard set image");
            }
            else
            {
                var data = new System.Windows.DataObject();
                if (!string.IsNullOrEmpty(item.Text))
                {
                    data.SetText(item.Text);
                }

                if (!string.IsNullOrEmpty(item.Html))
                {
                    data.SetData(System.Windows.DataFormats.Html, item.Html);
                }

                System.Windows.Clipboard.SetDataObject(data, true);
                LogService.Info($"Clipboard set data hasText={!string.IsNullOrEmpty(item.Text)} hasHtml={!string.IsNullOrEmpty(item.Html)}");
            }

            if ((forcePaste || pasteMode == PasteMode.CopyAndPaste) && targetWindow != IntPtr.Zero)
            {
                LogService.Info("Paste path entered");
                FocusTargetWindow(targetWindow);
                WaitForForeground(targetWindow);

            ReleaseModifierKeys();
            Thread.Sleep(80);
            try
            {
                System.Windows.Forms.SendKeys.SendWait("^v");
                LogService.Info($"SendKeys ^v used foreground=0x{NativeMethods.GetForegroundWindow().ToInt64():X}");
            }
            catch (Exception ex)
            {
                LogService.Error("SendKeys failed, falling back to SendInput", ex);
                var sendInputOk = SendCtrlV();
                LogService.Info($"Send Ctrl+V result={sendInputOk} foreground=0x{NativeMethods.GetForegroundWindow().ToInt64():X}");
            }
        }
            else
            {
                LogService.Warn($"Paste skipped pasteMode={pasteMode} forcePaste={forcePaste} target=0x{targetWindow.ToInt64():X}");
            }
        }
        catch (Exception ex)
        {
            LogService.Error("Restore failed", ex);
        }
    }

    private static void WaitForForeground(IntPtr targetWindow)
    {
        for (var i = 0; i < 10; i++)
        {
            if (NativeMethods.GetForegroundWindow() == targetWindow)
            {
                Thread.Sleep(80);
                LogService.Info($"WaitForForeground success attempt={i}");
                return;
            }

            Thread.Sleep(50);
            FocusTargetWindow(targetWindow);
        }

        Thread.Sleep(150);
        LogService.Warn($"WaitForForeground timeout target=0x{targetWindow.ToInt64():X} foreground=0x{NativeMethods.GetForegroundWindow().ToInt64():X}");
    }

    private static void FocusTargetWindow(IntPtr targetWindow)
    {
        if (!NativeMethods.IsWindow(targetWindow))
        {
            LogService.Warn($"FocusTargetWindow invalid hwnd=0x{targetWindow.ToInt64():X}");
            return;
        }

        if (NativeMethods.IsIconic(targetWindow))
        {
            NativeMethods.ShowWindow(targetWindow, NativeMethods.SwRestore);
        }

        var bring = NativeMethods.BringWindowToTop(targetWindow);
        var setForeground = NativeMethods.SetForegroundWindow(targetWindow);
        LogService.Info($"FocusTargetWindow simple bring={bring} setForeground={setForeground}");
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

    private static bool SendCtrlV()
    {
        var inputs = new[]
        {
            KeyInput(NativeMethods.VkControl, 0),
            KeyInput(NativeMethods.VkV, 0),
            KeyInput(NativeMethods.VkV, NativeMethods.KeyeventfKeyup),
            KeyInput(NativeMethods.VkControl, NativeMethods.KeyeventfKeyup)
        };

        var sent = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        LogService.Info($"SendCtrlV sent={sent}/{inputs.Length}");
        return sent == inputs.Length;
    }

    private static void ReleaseModifierKeys()
    {
        var inputs = new[]
        {
            KeyInput(NativeMethods.VkShift, NativeMethods.KeyeventfKeyup),
            KeyInput(NativeMethods.VkControl, NativeMethods.KeyeventfKeyup),
            KeyInput(NativeMethods.VkAlt, NativeMethods.KeyeventfKeyup)
        };

        var sent = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        LogService.Info($"ReleaseModifierKeys sent={sent}/{inputs.Length}");
    }

    private static NativeMethods.INPUT KeyInput(ushort key, uint flags)
    {
        return new NativeMethods.INPUT
        {
            type = NativeMethods.InputKeyboard,
            u = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = key,
                    dwFlags = flags
                }
            }
        };
    }
}
