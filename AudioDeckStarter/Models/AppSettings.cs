namespace AudioDeckStarter.Models;

public sealed class AppSettings
{
    public List<string> VisibleDeviceIds { get; set; } = [];
    public List<string> MirrorDeviceIds { get; set; } = [];
    public bool AlwaysOnTop { get; set; }

    // Default hotkey: Ctrl + Alt + Space
    public uint HotkeyModifiers { get; set; } = (uint)(Services.HotkeyModifiers.Control | Services.HotkeyModifiers.Alt | Services.HotkeyModifiers.NoRepeat);
    public uint HotkeyVirtualKey { get; set; } = 0x20;
}
