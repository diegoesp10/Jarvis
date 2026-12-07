using Jarvis.Core.Audio;
using Jarvis.Core.Speech;

namespace Jarvis.Evaluation.Running;

internal sealed class NoSpeakerVerification : ISpeakerVerifier
{
    public bool IsAvailable => false;

    public bool IsEnrolled => false;

    public SpeakerMatch Identify(AudioClip speech) => SpeakerMatch.Unknown;

    public Task<EnrollmentResult> EnrollAsync(IReadOnlyList<AudioClip> samples, EnrollmentMode mode, CancellationToken ct) =>
        throw new NotSupportedException("The evaluation never learns voices.");
}
