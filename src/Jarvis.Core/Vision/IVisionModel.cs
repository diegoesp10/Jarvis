namespace Jarvis.Core.Vision;

public interface IVisionModel
{
    Task<string> DescribeAsync(ReadOnlyMemory<byte> image, ImageKind kind, string question, CancellationToken ct);
}
