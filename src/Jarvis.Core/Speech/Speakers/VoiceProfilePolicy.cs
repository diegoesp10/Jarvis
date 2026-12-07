namespace Jarvis.Core.Speech.Speakers;

public sealed record VoiceProfilePolicy(float Threshold, float MinThreshold, float AdaptMargin, int MaxEnrolled, int MaxAdapted);
