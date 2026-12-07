namespace Jarvis.Core.Speech.Speakers;

public static class Embeddings
{
    public static float[] Normalize(ReadOnlySpan<float> vector)
    {
        var length = MathF.Sqrt(Similarity(vector, vector));
        var normalized = new float[vector.Length];
        for (var index = 0; index < vector.Length; index++)
            normalized[index] = length > 0 ? vector[index] / length : 0;

        return normalized;
    }

    public static float Similarity(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        if (a.Length != b.Length)
            throw new ArgumentException($"Embeddings differ in size ({a.Length} and {b.Length}).", nameof(b));

        var total = 0f;
        for (var index = 0; index < a.Length; index++)
            total += a[index] * b[index];

        return total;
    }
}
