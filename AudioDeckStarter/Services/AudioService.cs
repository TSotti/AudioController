using System.Diagnostics;
using AudioDeckStarter.Models;
using NAudio.CoreAudioApi;

namespace AudioDeckStarter.Services;

public sealed class AudioService
{
    private readonly MMDeviceEnumerator _enumerator = new();

    public IReadOnlyList<AudioDeviceInfo> GetRenderDevices()
    {
        var defaultId = GetDefaultRenderDeviceId();
        var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);

        return devices
            .Select(d => new AudioDeviceInfo(
                d.ID,
                d.FriendlyName,
                d.ID == defaultId,
                d.AudioEndpointVolume.MasterVolumeLevelScalar,
                d.AudioEndpointVolume.Mute))
            .OrderByDescending(d => d.IsDefault)
            .ThenBy(d => d.Name)
            .ToList();
    }

    public IReadOnlyList<AudioSessionInfo> GetSessions(string deviceId)
    {
        using var device = GetDevice(deviceId);
        var sessions = device.AudioSessionManager.Sessions;
        var result = new List<AudioSessionInfo>();

        for (var i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];
            var pid = SafeGetProcessId(session);
            var name = SafeGetName(session, pid);
            if (string.IsNullOrWhiteSpace(name)) name = pid > 0 ? $"PID {pid}" : "Sessione audio";

            result.Add(new AudioSessionInfo(
            session.GetSessionInstanceIdentifier,
            name,
            pid,
            session.SimpleAudioVolume.Volume,
            session.SimpleAudioVolume.Mute,
            SafeGetIconPath(session)));
        }

        return result
            .GroupBy(s => s.Id)
            .Select(g => g.First())
            .OrderBy(s => s.Name)
            .ToList();
    }

    public string GetDefaultRenderDeviceId()
        => _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;

    public void SetEndpointVolume(string deviceId, float volume)
    {
        using var device = GetDevice(deviceId);
        device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(volume, 0, 1);
    }

    public void SetEndpointMute(string deviceId, bool muted)
    {
        using var device = GetDevice(deviceId);
        device.AudioEndpointVolume.Mute = muted;
    }
    private static string? SafeGetIconPath(AudioSessionControl session)
    {
        try
        {
            return string.IsNullOrWhiteSpace(session.IconPath)
                ? null
                : session.IconPath;
        }
        catch
        {
            return null;
        }
    }
    public void SetSessionVolume(string deviceId, string sessionInstanceId, float volume)
    {
        var session = FindSession(deviceId, sessionInstanceId);
        if (session is not null)
            session.SimpleAudioVolume.Volume = Math.Clamp(volume, 0, 1);
    }

    public void SetSessionMute(string deviceId, string sessionInstanceId, bool muted)
    {
        var session = FindSession(deviceId, sessionInstanceId);
        if (session is not null) session.SimpleAudioVolume.Mute = muted;
    }

    public void SetDefaultRenderDevice(string deviceId)
        => DefaultAudioDeviceSwitcher.SetDefaultEndpointAllRoles(deviceId);

    public MMDevice GetDevice(string deviceId) => _enumerator.GetDevice(deviceId);

    private AudioSessionControl? FindSession(string deviceId, string sessionInstanceId)
    {
        var device = GetDevice(deviceId);
        var sessions = device.AudioSessionManager.Sessions;

        for (var i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];
            if (session.GetSessionInstanceIdentifier == sessionInstanceId)
                return session;
        }

        return null;
    }

    private static int SafeGetProcessId(AudioSessionControl session)
    {
        try { return checked((int)session.GetProcessID); }
        catch { return 0; }
    }

    private static string SafeGetName(AudioSessionControl session, int pid)
    {
        if (!string.IsNullOrWhiteSpace(session.DisplayName)) return session.DisplayName;

        try
        {
            if (pid > 0) return Process.GetProcessById(pid).ProcessName;
        }
        catch { }

        try
        {
            if (session.IsSystemSoundsSession) return "Suoni di sistema";
        }
        catch { }

        return string.Empty;
    }
}
