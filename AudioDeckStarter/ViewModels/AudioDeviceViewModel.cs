using System.Collections.ObjectModel;
using System.Windows.Input;
using AudioDeckStarter.Models;
using AudioDeckStarter.Services;

namespace AudioDeckStarter.ViewModels;

public sealed class AudioDeviceViewModel : ObservableObject
{
    private readonly AudioService _audioService;
    private readonly MainViewModel _owner;
    private double _volumePercent;
    private bool _isMuted;
    private bool _isMirrorTarget;

    public string Id { get; }
    public string Name { get; }
    public bool IsDefault { get; }
    public ObservableCollection<AudioSessionViewModel> Sessions { get; } = [];
    public RelayCommand ToggleMuteCommand { get; }

    public double VolumePercent
    {
        get => _volumePercent;
        set
        {
            if (SetProperty(ref _volumePercent, value))
                _audioService.SetEndpointVolume(Id, (float)(value / 100.0));
        }
    }

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (SetProperty(ref _isMuted, value))
                _audioService.SetEndpointMute(Id, value);
        }
    }

    public bool IsMirrorTarget
    {
        get => _isMirrorTarget;
        set
        {
            if (SetProperty(ref _isMirrorTarget, value))
                _owner.ApplyMirrorSelection();
        }
    }

    public ICommand SetDefaultCommand { get; }
    public ICommand RefreshSessionsCommand { get; }

    public AudioDeviceViewModel(MainViewModel owner, AudioService audioService, AudioDeviceInfo info, bool isMirrorTarget)
    {
        _owner = owner;
        _audioService = audioService;
        Id = info.Id;
        Name = info.Name;
        IsDefault = info.IsDefault;
        _volumePercent = Math.Round(info.Volume * 100);
        _isMuted = info.IsMuted;
        _isMirrorTarget = isMirrorTarget;

        SetDefaultCommand = new RelayCommand(() => _owner.SetDefaultDevice(Id), () => !IsDefault);
        RefreshSessionsCommand = new RelayCommand(LoadSessions);
        ToggleMuteCommand = new RelayCommand(_ => IsMuted = !IsMuted);
        LoadSessions();
    }

    public void LoadSessions()
    {
        Sessions.Clear();

        foreach (var session in _audioService.GetSessions(Id))
            Sessions.Add(new AudioSessionViewModel(_audioService, Id, session));
    }

    public void RefreshSessionsFromSystem()
    {
        var systemSessions = _audioService.GetSessions(Id);

        var currentIds = Sessions
            .Select(s => s.SessionId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var systemIds = systemSessions
            .Select(s => s.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var i = Sessions.Count - 1; i >= 0; i--)
        {
            if (!systemIds.Contains(Sessions[i].SessionId))
                Sessions.RemoveAt(i);
        }

        foreach (var sessionInfo in systemSessions)
        {
            var existing = Sessions.FirstOrDefault(s =>
                string.Equals(s.SessionId, sessionInfo.Id, StringComparison.OrdinalIgnoreCase));

            if (existing is null)
            {
                Sessions.Add(new AudioSessionViewModel(_audioService, Id, sessionInfo));
            }
            else
            {
                existing.UpdateFrom(sessionInfo);
            }
        }
    }
    public void UpdateFrom(AudioDeviceInfo info)
    {
        var newVolume = Math.Round(info.Volume * 100);

        if (Math.Abs(_volumePercent - newVolume) > 0.5)
        {
            _volumePercent = newVolume;
            OnPropertyChanged(nameof(VolumePercent));
        }

        if (_isMuted != info.IsMuted)
        {
            _isMuted = info.IsMuted;
            OnPropertyChanged(nameof(IsMuted));
        }
    }
}
