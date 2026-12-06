namespace Jarvis.Actions.Power;

internal interface IPowerControl
{
    Task<bool> ShutdownAsync(TimeSpan delay, CancellationToken ct);

    Task<bool> RestartAsync(TimeSpan delay, CancellationToken ct);

    void Sleep(TimeSpan delay);

    Task<bool> CancelPendingAsync(CancellationToken ct);

    bool Lock();
}
