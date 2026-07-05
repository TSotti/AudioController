namespace AudioDeckStarter.Models;

public sealed record AudioSessionInfo(
    string Id,
    string Name,
    int ProcessId,
    float Volume,
    bool IsMuted,
    string? IconPath
);