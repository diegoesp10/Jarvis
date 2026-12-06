namespace Jarvis.Infrastructure.Audio;

internal sealed class FrameBuilder(int frameSamples)
{
    private float[] current = new float[frameSamples];
    private int filled;

    public void Append(ReadOnlySpan<float> samples, Queue<ReadOnlyMemory<float>> completed)
    {
        while (!samples.IsEmpty)
        {
            var count = Math.Min(samples.Length, current.Length - filled);
            samples[..count].CopyTo(current.AsSpan(filled));
            samples = samples[count..];
            filled += count;
            CompleteIfFull(completed);
        }
    }

    public void AppendSilence(int sampleCount, Queue<ReadOnlyMemory<float>> completed)
    {
        while (sampleCount > 0)
        {
            var count = Math.Min(sampleCount, current.Length - filled);
            filled += count;
            sampleCount -= count;
            CompleteIfFull(completed);
        }
    }

    private void CompleteIfFull(Queue<ReadOnlyMemory<float>> completed)
    {
        if (filled < current.Length)
            return;

        completed.Enqueue(current);
        current = new float[current.Length];
        filled = 0;
    }
}
