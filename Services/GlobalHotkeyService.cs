using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace VoiceToText.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 9001;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint VkV = 0x56;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    private const byte KeyControl = 0x11;
    private const byte KeyV = 0x56;
    private const uint KeyeventfKeyup = 0x0002;

    private HwndSource? _source;
    private IntPtr _hwnd;
    private bool _registered;

    public event Action? HotkeyPressed;

    public bool Register(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
        _registered = RegisterHotKey(hwnd, HotkeyId, ModControl | ModAlt, VkV);
        return _registered;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public static void SendCtrlV()
    {
        keybd_event(KeyControl, 0, 0, UIntPtr.Zero);
        keybd_event(KeyV, 0, 0, UIntPtr.Zero);
        keybd_event(KeyV, 0, KeyeventfKeyup, UIntPtr.Zero);
        keybd_event(KeyControl, 0, KeyeventfKeyup, UIntPtr.Zero);
    }

    public void Dispose()
    {
        if (_registered && _hwnd != IntPtr.Zero)
        {
            UnregisterHotKey(_hwnd, HotkeyId);
            _registered = false;
        }
        _source?.RemoveHook(WndProc);
    }
}
