using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AudioDeckStarter.Services;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0x0000,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
    NoRepeat = 0x4000
}

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x4A11;

    private HwndSource? _source;
    private IntPtr _handle;
    private Action? _callback;
    private bool _registered;

    public void Register(Window window, uint modifiers, uint virtualKey, Action callback)
    {
        Unregister();

        _handle = new WindowInteropHelper(window).Handle;
        if (_handle == IntPtr.Zero) return;

        _source = HwndSource.FromHwnd(_handle);
        _source?.AddHook(WndProc);
        _callback = callback;

        if (!RegisterHotKey(_handle, HotkeyId, modifiers, virtualKey))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Impossibile registrare la combinazione di tasti scelta.");

        _registered = true;
    }

    public void Unregister()
    {
        if (_registered && _handle != IntPtr.Zero)
        {
            UnregisterHotKey(_handle, HotkeyId);
        }

        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }

        _registered = false;
        _callback = null;
        _handle = IntPtr.Zero;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            _callback?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose() => Unregister();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
