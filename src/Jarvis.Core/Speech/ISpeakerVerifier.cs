using Jarvis.Core.Audio;

namespace Jarvis.Core.Speech;

public enum SpeakerMatch
{
    Unknown,
    Owner,
    Stranger,
}

public enum EnrollmentMode
{
    Replace,
    Extend,
}

public sealed record EnrollmentResult(int Accepted, int Rejected, int Samples);

public interface ISpeakerVerifier
{
    bool IsAvailable { get; }

    bool IsEnrolled { get; }

    SpeakerMatch Identify(AudioClip speech);

    Task<EnrollmentResult> EnrollAsync(IReadOnlyList<AudioClip> samples, EnrollmentMode mode, CancellationToken ct);
}
