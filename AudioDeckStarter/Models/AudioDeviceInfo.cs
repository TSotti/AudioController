namespace AudioDeckStarter.Models;

public sealed record AudioDeviceInfo(
    string Id,
    string Name,
    bool IsDefault,
    float Volume,
    bool IsMuted
);
