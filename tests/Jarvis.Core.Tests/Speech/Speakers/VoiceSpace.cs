using Jarvis.Core.Speech.Speakers;

namespace Jarvis.Core.Tests.Speech.Speakers;

internal sealed class VoiceSpace(int seed)
{
    private const int Dimension = 256;

    private readonly Random random = new(seed);

    public float[] Voice() => Embeddings.Normalize(Gaussian(1f));

    public float[] Sample(float[] voice, float noise = 0.5f)
    {
        var jitter = Gaussian(noise / MathF.Sqrt(Dimension));
        for (var index = 0; index < Dimension; index++)
            jitter[index] += voice[index];

        return Embeddings.Normalize(jitter);
    }

    public List<float[]> Samples(float[] voice, int count, float noise = 0.5f) =>
        [.. Enumerable.Range(0, count).Select(_ => Sample(voice, noise))];

    private float[] Gaussian(float deviation)
    {
        var values = new float[Dimension];
        for (var index = 0; index < Dimension; index++)
        {
            var u1 = 1.0 - random.NextDouble();
            var u2 = random.NextDouble();
            values[index] = deviation * (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        return values;
    }
}
