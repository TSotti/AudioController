using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AudioDeckStarter.Models;
using AudioDeckStarter.Services;

namespace AudioDeckStarter.ViewModels;

public sealed class AudioSessionViewModel : ObservableObject
{
    private readonly AudioService _audioService;
    private double _volumePercent;
    private bool _isMuted;
    private ImageSource? _appIcon;

    public string DeviceId { get; }
    public string SessionId { get; }
    public string Name { get; }
    public int ProcessId { get; }

    public ImageSource? AppIcon
    {
        get => _appIcon;
        private set => SetProperty(ref _appIcon, value);
    }

    public double VolumePercent
    {
        get => _volumePercent;
        set
        {
            if (SetProperty(ref _volumePercent, value))
                _audioService.SetSessionVolume(DeviceId, SessionId, (float)(value / 100.0));
        }
    }

    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (SetProperty(ref _isMuted, value))
                _audioService.SetSessionMute(DeviceId, SessionId, value);
        }
    }

    public AudioSessionViewModel(AudioService audioService, string deviceId, AudioSessionInfo info)
    {
        _audioService = audioService;
        DeviceId = deviceId;
        SessionId = info.Id;
        Name = info.Name;
        ProcessId = info.ProcessId;
        _volumePercent = Math.Round(info.Volume * 100);
        _isMuted = info.IsMuted;
        _appIcon = TryLoadSessionIcon(info);
    }

    public void UpdateFrom(AudioSessionInfo info)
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

        if (AppIcon is null)
            AppIcon = TryLoadSessionIcon(info);
    }

    private static ImageSource? TryLoadSessionIcon(AudioSessionInfo info)
    {
        var iconFromSession = TryLoadIconFromPath(info.IconPath);
        if (iconFromSession is not null)
            return iconFromSession;

        var processPath = TryGetProcessPath(info.ProcessId);
        return TryLoadIconFromPath(processPath);
    }

    private static ImageSource? TryLoadIconFromPath(string? rawPath)
    {
        var path = NormalizeIconPath(rawPath);

        if (string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);

            if (icon is null)
                return null;

            var image = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromWidthAndHeight(24, 24));

            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    private static string? NormalizeIconPath(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return null;

        var path = Environment.ExpandEnvironmentVariables(rawPath.Trim().Trim('"'));

        if (File.Exists(path))
            return path;

        var commaIndex = path.LastIndexOf(',');

        if (commaIndex > 2)
        {
            var withoutIconIndex = path[..commaIndex].Trim().Trim('"');

            if (File.Exists(withoutIconIndex))
                return withoutIconIndex;
        }

        return null;
    }

    private static string? TryGetProcessPath(int processId)
    {
        if (processId <= 0)
            return null;

        try
        {
            using var process = Process.GetProcessById(processId);
            var path = process.MainModule?.FileName;

            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                return path;
        }
        catch
        {
            // Alcuni giochi/processi protetti bloccano MainModule.
        }

        return TryGetProcessPathWithWinApi(processId);
    }

    private static string? TryGetProcessPathWithWinApi(int processId)
    {
        var handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);

        if (handle == IntPtr.Zero)
            return null;

        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;

            if (!QueryFullProcessImageName(handle, 0, buffer, ref size))
                return null;

            var path = buffer.ToString();

            return File.Exists(path) ? path : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private const int PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(
        int dwDesiredAccess,
        bool bInheritHandle,
        int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool QueryFullProcessImageName(
        IntPtr hProcess,
        int dwFlags,
        StringBuilder lpExeName,
        ref int lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}