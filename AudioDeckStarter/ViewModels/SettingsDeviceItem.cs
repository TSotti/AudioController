using AudioDeckStarter.Services;

namespace AudioDeckStarter.ViewModels;

public sealed class SettingsDeviceItem : ObservableObject
{
    private bool _isVisible;

    public string Id { get; }
    public string Name { get; }
    public bool IsDefault { get; }
    public bool CanChangeVisibility => !IsDefault;

    public bool IsVisible
    {
        get => _isVisible;
        set => SetProperty(ref _isVisible, value);
    }

    public SettingsDeviceItem(string id, string name, bool isDefault, bool isVisible)
    {
        Id = id;
        Name = name;
        IsDefault = isDefault;
        _isVisible = isVisible || isDefault;
    }
}
