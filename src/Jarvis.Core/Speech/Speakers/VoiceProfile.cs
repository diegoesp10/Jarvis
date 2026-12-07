namespace Jarvis.Core.Speech.Speakers;

public sealed class VoiceProfile
{
    public const int MinimumSamples = 3;

    private const int TopMatches = 3;
    private const float OutlierGap = 0.15f;
    private const float RedundantSimilarity = 0.97f;
    private const float CalibrationSpread = 2f;

    private VoiceProfile(IReadOnlyList<VoiceTemplate> templates, float threshold)
    {
        Templates = templates;
        Threshold = threshold;
    }

    public IReadOnlyList<VoiceTemplate> Templates { get; }

    public float Threshold { get; }

    public static VoiceProfile Restore(IReadOnlyList<VoiceTemplate> templates, float threshold) =>
        templates.Count > 0
            ? new VoiceProfile([.. templates], threshold)
            : throw new ArgumentException("A voice profile needs at least one sample.", nameof(templates));

    public static VoiceEnrollment Enroll(IReadOnlyList<float[]> samples, VoiceProfilePolicy policy, DateTimeOffset now)
    {
        EnsureEnough(samples.Count, $"Only {samples.Count} clear phrases were recorded; at least {MinimumSamples} are needed.");

        var consistency = LeaveOneOut(samples);
        var cutoff = MathF.Max(policy.MinThreshold, Median(consistency) - OutlierGap);
        var kept = samples.Where((_, index) => consistency[index] >= cutoff).ToList();
        EnsureEnough(
            kept.Count,
            $"Only {kept.Count} phrases sounded like the same voice; at least {MinimumSamples} are needed. Record them again somewhere quieter.");

        var enrolled = Create(kept, VoiceSampleSource.Enrolled, now).TakeLast(policy.MaxEnrolled).ToList();
        return new VoiceEnrollment(new VoiceProfile(enrolled, Calibrate(enrolled, policy)), kept.Count, samples.Count - kept.Count);
    }

    public bool Accepts(float score) => score >= Threshold;

    public float Score(ReadOnlySpan<float> embedding)
    {
        Span<float> similarities = Templates.Count <= 64 ? stackalloc float[Templates.Count] : new float[Templates.Count];
        for (var index = 0; index < Templates.Count; index++)
            similarities[index] = Embeddings.Similarity(Templates[index].Embedding, embedding);

        return TopMean(similarities);
    }

    public VoiceEnrollment Extend(IReadOnlyList<float[]> samples, VoiceProfilePolicy policy, DateTimeOffset now)
    {
        var kept = samples.Where(sample => Score(sample) >= policy.MinThreshold).ToList();
        if (kept.Count == 0)
            throw new InvalidOperationException("None of the new phrases sounded like the voice already learned, so nothing was added.");

        var enrolled = Sources(VoiceSampleSource.Enrolled)
            .Concat(Create(kept, VoiceSampleSource.Enrolled, now))
            .TakeLast(policy.MaxEnrolled)
            .ToList();
        var profile = new VoiceProfile([.. enrolled, .. Sources(VoiceSampleSource.Adapted)], Calibrate(enrolled, policy));
        return new VoiceEnrollment(profile, kept.Count, samples.Count - kept.Count);
    }

    public VoiceProfile? Adapt(float[] embedding, float score, VoiceProfilePolicy policy, DateTimeOffset now)
    {
        if (policy.MaxAdapted == 0 || score < Threshold + policy.AdaptMargin || IsRedundant(embedding))
            return null;

        var adapted = Sources(VoiceSampleSource.Adapted)
            .Append(new VoiceTemplate(embedding, VoiceSampleSource.Adapted, now))
            .TakeLast(policy.MaxAdapted);
        return new VoiceProfile([.. Sources(VoiceSampleSource.Enrolled), .. adapted], Threshold);
    }

    private static float Calibrate(IReadOnlyList<VoiceTemplate> enrolled, VoiceProfilePolicy policy)
    {
        if (enrolled.Count < MinimumSamples)
            return policy.Threshold;

        var scores = LeaveOneOut([.. enrolled.Select(template => template.Embedding)]);
        var mean = scores.Average();
        var deviation = MathF.Sqrt(scores.Average(score => (score - mean) * (score - mean)));
        return MathF.Min(MathF.Max(mean - (CalibrationSpread * deviation), policy.MinThreshold), policy.Threshold);
    }

    private static float[] LeaveOneOut(IReadOnlyList<float[]> samples)
    {
        var scores = new float[samples.Count];
        var others = new float[samples.Count - 1];
        for (var index = 0; index < samples.Count; index++)
        {
            var slot = 0;
            for (var other = 0; other < samples.Count; other++)
            {
                if (other != index)
                    others[slot++] = Embeddings.Similarity(samples[index], samples[other]);
            }

            scores[index] = TopMean(others);
        }

        return scores;
    }

    private static float TopMean(Span<float> similarities)
    {
        if (similarities.IsEmpty)
            return 0;

        similarities.Sort();
        var top = similarities[^Math.Min(TopMatches, similarities.Length)..];
        var total = 0f;
        foreach (var similarity in top)
            total += similarity;

        return total / top.Length;
    }

    private static float Median(float[] values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private static void EnsureEnough(int count, string message)
    {
        if (count < MinimumSamples)
            throw new InvalidOperationException(message);
    }

    private static IEnumerable<VoiceTemplate> Create(IEnumerable<float[]> embeddings, VoiceSampleSource source, DateTimeOffset now) =>
        embeddings.Select(embedding => new VoiceTemplate(embedding, source, now));

    private IEnumerable<VoiceTemplate> Sources(VoiceSampleSource source) => Templates.Where(template => template.Source == source);

    private bool IsRedundant(float[] embedding) =>
        Templates.Any(template => Embeddings.Similarity(template.Embedding, embedding) >= RedundantSimilarity);
}
