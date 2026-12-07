using System.Collections.Frozen;
using System.Drawing;
using Jarvis.Actions.Imaging;

namespace Jarvis.Actions.Files;

internal sealed class GdiPictureReader : IPictureReader
{
    private const int OrientationTag = 0x0112;
    private const long MaxBytes = 64L * 1024 * 1024;

    private static readonly FrozenSet<string> Formats = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff");

    public bool CanRead(string path) => Formats.Contains(Path.GetExtension(path));

    public Task<byte[]> ReadAsync(string path, CancellationToken ct) => Task.Run(() => Encode(path), ct);

    private static byte[] Encode(string path)
    {
        if (new FileInfo(path).Length > MaxBytes)
            throw new InvalidDataException($"{Path.GetFileName(path)} is too big to look at.");

        using var stream = File.OpenRead(path);
        using var image = Load(stream, path);
        Orient(image);
        return PngEncoder.Encode(image);
    }

    private static Image Load(Stream stream, string path)
    {
        try
        {
            return Image.FromStream(stream);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"{Path.GetFileName(path)} is not a picture that can be opened.", ex);
        }
    }

    private static void Orient(Image image)
    {
        if (!image.PropertyIdList.Contains(OrientationTag) || image.GetPropertyItem(OrientationTag)?.Value is not [var orientation, ..])
            return;

        var correction = orientation switch
        {
            2 => RotateFlipType.RotateNoneFlipX,
            3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX,
            6 => RotateFlipType.Rotate90FlipNone,
            7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone,
        };

        if (correction != RotateFlipType.RotateNoneFlipNone)
            image.RotateFlip(correction);
    }
}
