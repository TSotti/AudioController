using System.Collections.ObjectModel;
using System.Windows.Input;
using AudioDeckStarter.Models;
using AudioDeckStarter.Services;

namespace AudioDeckStarter.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly AudioService _audioService;
    private readonly AudioMirrorService _mirrorService;
    private readonly AppSettingsService _settingsService;
    private AppSettings _settings;
    private string _status = "Pronto";
    private bool _isLiveRefreshRunning;
    public ObservableCollection<AudioDeviceViewModel> Devices { get; } = [];

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public AppSettings Settings => _settings;

    public ICommand RefreshCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public event Action? SettingsRequested;

    public MainViewModel(AudioService audioService, AudioMirrorService mirrorService, AppSettingsService settingsService, AppSettings settings)
    {
        _audioService = audioService;
        _mirrorService = mirrorService;
        _settingsService = settingsService;
        _settings = settings;

        RefreshCommand = new RelayCommand(Refresh);
        OpenSettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke());
        Refresh();
    }

    public void Refresh()
    {
        var allDevices = _audioService.GetRenderDevices();
        var visibleIds = new HashSet<string>(_settings.VisibleDeviceIds, StringComparer.OrdinalIgnoreCase);
        var mirrorIds = new HashSet<string>(_settings.MirrorDeviceIds, StringComparer.OrdinalIgnoreCase);

        Devices.Clear();
        foreach (var device in allDevices.Where(d => d.IsDefault || visibleIds.Contains(d.Id)))
        {
            Devices.Add(new AudioDeviceViewModel(this, _audioService, device, mirrorIds.Contains(device.Id)));
        }

        ApplyMirrorSelection(save: false);
        Status = $"{Devices.Count} dispositivo/i visualizzato/i";
    }

    public void ReplaceSettings(AppSettings settings)
    {
        _settings = settings;
        _settingsService.Save(_settings);
        Refresh();
    }

    public void SetDefaultDevice(string deviceId)
    {
        try
        {
            _audioService.SetDefaultRenderDevice(deviceId);
            Status = "Dispositivo predefinito cambiato";
            Refresh();
        }
        catch (Exception ex)
        {
            Status = $"Errore cambio uscita: {ex.Message}";
        }
    }

    public void ApplyMirrorSelection(bool save = true)
    {
        _settings.MirrorDeviceIds = Devices
            .Where(d => d.IsMirrorTarget && !d.IsDefault)
            .Select(d => d.Id)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (save) _settingsService.Save(_settings);

        try
        {
            var sourceId = _audioService.GetDefaultRenderDeviceId();
            _mirrorService.Restart(sourceId, _settings.MirrorDeviceIds);
            Status = _settings.MirrorDeviceIds.Count > 0
                ? $"Mirror audio attivo su {_settings.MirrorDeviceIds.Count} dispositivo/i"
                : "Mirror audio disattivato";
        }
        catch (Exception ex)
        {
            _mirrorService.Stop();
            Status = $"Mirror non avviato: {ex.Message}";
        }
    }
    public void RefreshLiveAudioState()
    {
        if (_isLiveRefreshRunning)
            return;

        try
        {
            _isLiveRefreshRunning = true;

            var allDevices = _audioService.GetRenderDevices();
            var visibleIds = new HashSet<string>(_settings.VisibleDeviceIds, StringComparer.OrdinalIgnoreCase);

            var visibleDevices = allDevices
                .Where(d => d.IsDefault || visibleIds.Contains(d.Id))
                .ToList();

            var currentIds = Devices
                .Select(d => d.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var visibleDeviceIds = visibleDevices
                .Select(d => d.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var deviceListChanged =
                currentIds.Count != visibleDeviceIds.Count ||
                !currentIds.SetEquals(visibleDeviceIds);

            if (deviceListChanged)
            {
                Refresh();
                return;
            }

            foreach (var deviceInfo in visibleDevices)
            {
                var deviceVm = Devices.FirstOrDefault(d =>
                    string.Equals(d.Id, deviceInfo.Id, StringComparison.OrdinalIgnoreCase));

                if (deviceVm is null)
                    continue;

                deviceVm.UpdateFrom(deviceInfo);
                deviceVm.RefreshSessionsFromSystem();
            }
        }
        catch (Exception ex)
        {
            Status = $"Aggiornamento audio non riuscito: {ex.Message}";
        }
        finally
        {
            _isLiveRefreshRunning = false;
        }
    }
}
