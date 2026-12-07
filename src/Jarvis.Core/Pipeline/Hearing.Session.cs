using Jarvis.Core.Audio;
using Jarvis.Core.Speech;

namespace Jarvis.Core.Pipeline;

public sealed partial class Hearing
{
    internal sealed class Session : IAsyncDisposable
    {
        private static readonly TimeSpan OwnerCheckInterval = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan OwnerCheckWindow = TimeSpan.FromSeconds(1.5);

        private readonly Hearing hearing;
        private readonly SpeechTracker tracker;
        private readonly CancellationTokenSource stop;
        private readonly IAsyncEnumerator<ReadOnlyMemory<float>> microphone;
        private Task<bool>? nextFrame;
        private PendingAnswer? pending;
        private volatile bool watching;

        public Session(Hearing hearing, CancellationToken ct)
        {
            this.hearing = hearing;
            tracker = new SpeechTracker(hearing.voiceActivity);
            tracker.Reset();
            stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
            microphone = hearing.microphone.CaptureAsync(stop.Token).GetAsyncEnumerator(stop.Token);
        }

        public bool HasEnded { get; private set; }

        public async Task<string?> WaitForWakeWordAsync(CancellationToken ct)
        {
            tracker.Reset();
            while (await ReadFrameAsync(ct) is { } frame)
            {
                if (tracker.Accept(frame) is not { } speech || hearing.IsStranger(speech, out var match))
                    continue;

                if (await hearing.TranscribeAsync(speech, match, ct) is { } heard && hearing.TryFindWakeWord(heard.Text, out var request))
                    return request;
            }

            return null;
        }

        public async Task<Heard?> ListenAsync(TimeSpan timeout, bool fromAnyone, CancellationToken ct)
        {
            tracker.Reset();
            var since = hearing.timeProvider.GetTimestamp();
            while (await ReadFrameAsync(ct) is { } frame)
            {
                if (tracker.Accept(frame) is { } speech)
                {
                    var match = hearing.Identify(speech);
                    if (!fromAnyone && match == SpeakerMatch.Stranger)
                    {
                        hearing.LogStrangerIgnored(speech.Duration.TotalSeconds);
                        continue;
                    }

                    hearing.activity.ReportState(AssistantState.Thinking);
                    if (await hearing.TranscribeAsync(speech, match, ct) is { } heard)
                        return heard;

                    hearing.activity.ReportState(AssistantState.Listening);
                }
                else if (!tracker.IsSpeechActive && hearing.timeProvider.GetElapsedTime(since) > timeout)
                {
                    hearing.LogListenTimedOut(timeout);
                    return null;
                }
            }

            return null;
        }

        public Task<Heard?> ExpectAnswerAsync(TimeSpan timeout, bool fromAnyone, CancellationToken ct)
        {
            if (!watching)
                return ListenAsync(timeout, fromAnyone, ct);

            var answer = new PendingAnswer(timeout, fromAnyone);
            if (Interlocked.CompareExchange(ref pending, answer, null) is not null)
                throw new InvalidOperationException("Jarvis is already waiting for an answer.");

            return answer.WaitAsync(() => Interlocked.CompareExchange(ref pending, null, answer), ct);
        }

        public async Task<Heard?> ReplyWhileListeningAsync(Func<CancellationToken, Task> reply, CancellationToken ct)
        {
            using var replying = CancellationTokenSource.CreateLinkedTokenSource(ct);
            watching = true;
            var running = Task.Run(() => reply(replying.Token), CancellationToken.None);
            try
            {
                return await WatchAsync(running, replying.Cancel, ct);
            }
            finally
            {
                if (!running.IsCompleted)
                    await replying.CancelAsync();

                try
                {
                    await AwaitInterruptedAsync(running, replying.Token, ct);
                }
                finally
                {
                    watching = false;
                }
            }
        }

        private static async Task AwaitInterruptedAsync(Task reply, CancellationToken replyToken, CancellationToken ct)
        {
            try
            {
                await reply;
            }
            catch (OperationCanceledException) when (replyToken.IsCancellationRequested && !ct.IsCancellationRequested)
            {
            }
        }

        private async Task<Heard?> WatchAsync(Task reply, Action interrupt, CancellationToken ct)
        {
            tracker.Reset();
            var interrupting = false;
            TimeSpan? lastOwnerCheck = null;
            while (!reply.IsCompleted || interrupting || tracker.IsSpeechActive || Volatile.Read(ref pending) is not null)
            {
                var frame = await ReadFrameOrWakeAsync(reply.IsCompleted ? null : reply, ct);
                if (frame is null)
                {
                    if (HasEnded)
                        return null;

                    continue;
                }

                if (Volatile.Read(ref pending) is { } answer)
                {
                    await HearAnswerAsync(answer, frame.Value, ct);
                    continue;
                }

                if (tracker.Accept(frame.Value) is { } speech)
                {
                    lastOwnerCheck = null;
                    if (await InterruptionInAsync(speech, interrupting, interrupt, ct) is { } heard)
                        return heard;

                    if (interrupting)
                        return new Heard(string.Empty, speech, SpeakerMatch.Owner);

                    continue;
                }

                if (!tracker.IsSpeechActive)
                {
                    lastOwnerCheck = null;
                    continue;
                }

                if (!interrupting && IsOwnerTalkingOver(ref lastOwnerCheck))
                {
                    interrupting = true;
                    hearing.LogOwnerInterrupted();
                    interrupt();
                }
            }

            return null;
        }

        public void Flush()
        {
            while (NextFrame() is { IsCompletedSuccessfully: true, Result: true })
                TakeFrame();

            tracker.Reset();
        }

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            if (nextFrame is not null)
                await Task.WhenAny(nextFrame);

            await microphone.DisposeAsync();
            stop.Dispose();
        }

        private bool IsOwnerTalkingOver(ref TimeSpan? lastCheck)
        {
            var settings = hearing.settings;
            var duration = tracker.OngoingDuration;
            if (!settings.BargeIn || !hearing.speakers.IsEnrolled || duration < settings.BargeInMinSpeech)
                return false;

            if (lastCheck is { } previous && duration - previous < OwnerCheckInterval)
                return false;

            lastCheck = duration;
            return hearing.Identify(tracker.Recent(OwnerCheckWindow)) == SpeakerMatch.Owner;
        }

        private async Task<Heard?> InterruptionInAsync(AudioClip speech, bool interrupting, Action interrupt, CancellationToken ct)
        {
            if (interrupting)
                return await hearing.TranscribeAsync(speech, SpeakerMatch.Owner, ct);

            if (!hearing.settings.BargeIn || hearing.IsStranger(speech, out var match))
                return null;

            var heard = await hearing.TranscribeAsync(speech, match, ct);
            if (heard is null || (match != SpeakerMatch.Owner && !IsAddressedToJarvis(heard.Text)))
                return null;

            hearing.LogOwnerInterrupted();
            interrupt();
            return heard;
        }

        private bool IsAddressedToJarvis(string text) =>
            hearing.TryFindWakeWord(text, out _) || StopCommand.IsStop(text);

        private async Task HearAnswerAsync(PendingAnswer answer, ReadOnlyMemory<float> frame, CancellationToken ct)
        {
            if (answer.Since is null)
            {
                tracker.Reset();
                answer.Since = hearing.timeProvider.GetTimestamp();
            }

            if (tracker.Accept(frame) is { } speech)
            {
                var match = hearing.Identify(speech);
                if (!answer.FromAnyone && match == SpeakerMatch.Stranger)
                {
                    hearing.LogStrangerIgnored(speech.Duration.TotalSeconds);
                    return;
                }

                if (await hearing.TranscribeAsync(speech, match, ct) is { } heard)
                    Answer(answer, heard);
            }
            else if (!tracker.IsSpeechActive && hearing.timeProvider.GetElapsedTime(answer.Since.Value) > answer.Timeout)
            {
                hearing.LogListenTimedOut(answer.Timeout);
                Answer(answer, null);
            }
        }

        private void Answer(PendingAnswer answer, Heard? heard)
        {
            Interlocked.CompareExchange(ref pending, null, answer);
            tracker.Reset();
            answer.Complete(heard);
        }

        private async Task<ReadOnlyMemory<float>?> ReadFrameAsync(CancellationToken ct)
        {
            var move = NextFrame();
            await Task.WhenAny(move).WaitAsync(ct);
            return Complete(move);
        }

        private async Task<ReadOnlyMemory<float>?> ReadFrameOrWakeAsync(Task? wake, CancellationToken ct)
        {
            if (wake is null)
                return await ReadFrameAsync(ct);

            var move = NextFrame();
            await Task.WhenAny(move, wake).WaitAsync(ct);
            return move.IsCompleted ? Complete(move) : null;
        }

        private ReadOnlyMemory<float>? Complete(Task<bool> move)
        {
            if (move.IsCompletedSuccessfully && move.Result)
                return TakeFrame();

            nextFrame = null;
            HasEnded = true;
            if (move.Exception?.GetBaseException() is { } failure)
                hearing.LogMicrophoneStopped(failure);

            return null;
        }

        private Task<bool> NextFrame() => nextFrame ??= microphone.MoveNextAsync().AsTask();

        private ReadOnlyMemory<float> TakeFrame()
        {
            nextFrame = null;
            return microphone.Current;
        }

        private sealed class PendingAnswer(TimeSpan timeout, bool fromAnyone)
        {
            private readonly TaskCompletionSource<Heard?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public TimeSpan Timeout => timeout;

            public bool FromAnyone => fromAnyone;

            public long? Since { get; set; }

            public void Complete(Heard? heard) => completion.TrySetResult(heard);

            public async Task<Heard?> WaitAsync(Action abandon, CancellationToken ct)
            {
                try
                {
                    return await completion.Task.WaitAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    abandon();
                    throw;
                }
            }
        }
    }
}
