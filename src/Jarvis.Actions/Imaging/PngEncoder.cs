using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Jarvis.Actions.Imaging;

internal static class PngEncoder
{
    public const int MaxSide = 1280;

    public static byte[] Encode(Image image)
    {
        using var stream = new MemoryStream();
        var scale = (double)MaxSide / Math.Max(image.Width, image.Height);
        if (scale >= 1)
        {
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }

        var width = Math.Max(1, (int)Math.Round(image.Width * scale));
        var height = Math.Max(1, (int)Math.Round(image.Height * scale));
        using var resized = new Bitmap(width, height);
        using (var graphics = Graphics.FromImage(resized))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image, 0, 0, width, height);
        }

        resized.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
