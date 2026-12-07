using System.Runtime.InteropServices;
using System.Text.Json;
using Jarvis.Core.Audio;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Jarvis.Infrastructure.Audio;

internal sealed partial class AudioSessionDucker : IAudioDucker, IDisposable
{
    private const float Tolerance = 0.02f;

    private readonly AudioOptions settings;
    private readonly ILogger logger;
    private readonly DuckedSessionsFile ledger;
    private readonly Lock gate = new();
    private int holders;
    private IReadOnlyList<DuckedSession> ducked = [];

    public AudioSessionDucker(IOptions<AudioOptions> options, ILogger<AudioSessionDucker> logger)
    {
        settings = options.Value;
        this.logger = logger;
        ledger = new DuckedSessionsFile(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jarvis", "ducked-sessions.json"));
        RestoreLeftovers();
    }

    public IDisposable Duck()
    {
        if (settings.DuckOthersTo >= 100)
            return Scope.None;

        lock (gate)
        {
            if (holders++ == 0)
                ducked = LowerOthers();
        }

        return new Scope(this);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (holders == 0)
                return;

            holders = 0;
            RestoreDucked();
        }
    }

    private void Release()
    {
        lock (gate)
        {
            if (holders > 0 && --holders == 0)
                RestoreDucked();
        }
    }

    private void RestoreDucked()
    {
        Restore(ducked);
        ducked = [];
    }

    private void RestoreLeftovers()
    {
        IReadOnlyList<DuckedSession> leftovers = [];
        Attempt(() => leftovers = ledger.Load());
        if (Restore(leftovers) is > 0 and var restored)
            LogLeftoversRestored(restored);
    }

    private List<DuckedSession> LowerOthers()
    {
        var level = settings.DuckOthersTo / 100f;
        List<DuckedSession> lowered = [];
        Attempt(() => ForEachSession(session =>
        {
            if (!IsOtherAppPlaying(session))
                return;

            var volume = session.SimpleAudioVolume;
            var original = volume.Volume;
            volume.Volume = original * level;
            lowered.Add(new DuckedSession(session.GetSessionInstanceIdentifier, session.GetSessionIdentifier, original, volume.Volume));
        }));

        Attempt(() => ledger.Save(lowered));
        if (lowered.Count > 0)
            LogDucked(lowered.Count, settings.DuckOthersTo);

        return lowered;
    }

    private int Restore(IReadOnlyList<DuckedSession> sessions)
    {
        if (sessions.Count == 0)
            return 0;

        var pending = sessions.ToList();
        var restored = 0;
        Attempt(() => ForEachSession(session =>
        {
            var instance = session.GetSessionInstanceIdentifier;
            var match = pending.Find(entry => entry.InstanceId == instance)
                ?? pending.Find(entry => entry.SessionId == session.GetSessionIdentifier);
            if (match is null)
                return;

            pending.Remove(match);
            var volume = session.SimpleAudioVolume;
            if (Math.Abs(volume.Volume - match.Lowered) > Tolerance)
                return;

            volume.Volume = match.Original;
            restored++;
        }));

        Attempt(ledger.Delete);
        return restored;
    }

    private static bool IsOtherAppPlaying(AudioSessionControl session) =>
        session.State == AudioSessionState.AudioSessionStateActive
        && !session.IsSystemSoundsSession
        && session.GetProcessID != Environment.ProcessId
        && session.SimpleAudioVolume is { Mute: false, Volume: > 0 };

    private static void ForEachSession(Action<AudioSessionControl> visit)
    {
        using var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (device)
            {
                var manager = device.AudioSessionManager;
                manager.RefreshSessions();
                var sessions = manager.Sessions;
                for (var index = 0; index < sessions.Count; index++)
                {
                    using var session = sessions[index];
                    visit(session);
                }
            }
        }
    }

    private void Attempt(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or IOException or UnauthorizedAccessException or JsonException)
        {
            LogDuckingFailed(ex);
        }
    }

    private sealed class Scope(AudioSessionDucker? owner) : IDisposable
    {
        public static readonly IDisposable None = new Scope(null);

        private int released;

        public void Dispose()
        {
            if (owner is not null && Interlocked.Exchange(ref released, 1) == 0)
                owner.Release();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Lowered {Count} other apps to {Percent} % while Jarvis is in a conversation")]
    private partial void LogDucked(int count, int percent);

    [LoggerMessage(Level = LogLevel.Information, Message = "Restored the volume of {Count} apps that Jarvis left lowered last time")]
    private partial void LogLeftoversRestored(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not change the volume of other apps")]
    private partial void LogDuckingFailed(Exception exception);
}
