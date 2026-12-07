namespace Jarvis.Core.Speech.Speakers;

public enum VoiceSampleSource
{
    Enrolled,
    Adapted,
}

public sealed record VoiceTemplate(float[] Embedding, VoiceSampleSource Source, DateTimeOffset AddedAt);
