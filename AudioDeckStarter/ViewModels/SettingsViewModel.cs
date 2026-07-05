using System.Collections.ObjectModel;
using System.Windows.Input;
using AudioDeckStarter.Models;
using AudioDeckStarter.Services;

namespace AudioDeckStarter.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private bool _alwaysOnTop;
    private bool _ctrl;
    private bool _alt;
    private bool _shift;
    private bool _win;
    private uint _hotkeyVirtualKey;
    private string _hotkeyDisplay = string.Empty;

    public ObservableCollection<SettingsDeviceItem> Devices { get; } = [];

    public bool AlwaysOnTop
    {
        get => _alwaysOnTop;
        set => SetProperty(ref _alwaysOnTop, value);
    }

    public bool Ctrl { get => _ctrl; set => SetProperty(ref _ctrl, value); }
    public bool Alt { get => _alt; set => SetProperty(ref _alt, value); }
    public bool Shift { get => _shift; set => SetProperty(ref _shift, value); }
    public bool Win { get => _win; set => SetProperty(ref _win, value); }

    public uint HotkeyVirtualKey
    {
        get => _hotkeyVirtualKey;
        set
        {
            if (SetProperty(ref _hotkeyVirtualKey, value))
                HotkeyDisplay = $"VK {value}";
        }
    }

    public string HotkeyDisplay
    {
        get => _hotkeyDisplay;
        set => SetProperty(ref _hotkeyDisplay, value);
    }

    public ICommand SelectAllCommand { get; }
    public ICommand OnlyDefaultCommand { get; }

    public SettingsViewModel(AudioService audioService, AppSettings settings)
    {
        var visibleIds = new HashSet<string>(settings.VisibleDeviceIds, StringComparer.OrdinalIgnoreCase);
        foreach (var device in audioService.GetRenderDevices())
        {
            Devices.Add(new SettingsDeviceItem(device.Id, device.Name, device.IsDefault, device.IsDefault || visibleIds.Contains(device.Id)));
        }

        AlwaysOnTop = settings.AlwaysOnTop;
        var modifiers = (HotkeyModifiers)settings.HotkeyModifiers;
        Ctrl = modifiers.HasFlag(HotkeyModifiers.Control);
        Alt = modifiers.HasFlag(HotkeyModifiers.Alt);
        Shift = modifiers.HasFlag(HotkeyModifiers.Shift);
        Win = modifiers.HasFlag(HotkeyModifiers.Win);
        HotkeyVirtualKey = settings.HotkeyVirtualKey;
        HotkeyDisplay = KeyNameFromVirtualKey(settings.HotkeyVirtualKey);

        SelectAllCommand = new RelayCommand(() => { foreach (var d in Devices) d.IsVisible = true; });
        OnlyDefaultCommand = new RelayCommand(() => { foreach (var d in Devices) d.IsVisible = d.IsDefault; });
    }

    public AppSettings ToSettings(AppSettings previous)
    {
        previous.AlwaysOnTop = AlwaysOnTop;
        previous.VisibleDeviceIds = Devices
            .Where(d => d.IsVisible && !d.IsDefault)
            .Select(d => d.Id)
            .ToList();

        var modifiers = HotkeyModifiers.NoRepeat;
        if (Ctrl) modifiers |= HotkeyModifiers.Control;
        if (Alt) modifiers |= HotkeyModifiers.Alt;
        if (Shift) modifiers |= HotkeyModifiers.Shift;
        if (Win) modifiers |= HotkeyModifiers.Win;

        previous.HotkeyModifiers = (uint)modifiers;
        previous.HotkeyVirtualKey = HotkeyVirtualKey == 0 ? 0x20u : HotkeyVirtualKey;
        return previous;
    }

    public static string KeyNameFromVirtualKey(uint vk)
        => vk switch
        {
            0x20 => "Space",
            0x1B => "Esc",
            >= 0x30 and <= 0x39 => ((char)vk).ToString(),
            >= 0x41 and <= 0x5A => ((char)vk).ToString(),
            _ => $"VK {vk}"
        };
}
