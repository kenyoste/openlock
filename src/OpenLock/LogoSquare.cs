using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace OpenLock
{
    internal static class LogoSquare
    {
        internal static Bitmap FitSquare(Bitmap source, int outputSize)
        {
            if (source == null || outputSize < 1)
                return null;

            Rectangle bounds = GetContentBounds(source);
            if (bounds.Width < 2 || bounds.Height < 2)
                bounds = new Rectangle(0, 0, source.Width, source.Height);

            int pad = (int)Math.Max(4, Math.Max(bounds.Width, bounds.Height) * 0.05);
            bounds.Inflate(pad, pad);
            bounds.Intersect(new Rectangle(0, 0, source.Width, source.Height));

            var result = new Bitmap(outputSize, outputSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(result))
            {
                graphics.Clear(Color.Transparent);
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.SmoothingMode = SmoothingMode.HighQuality;

                float scale = Math.Min(
                    outputSize / (float)bounds.Width,
                    outputSize / (float)bounds.Height);
                float drawW = bounds.Width * scale;
                float drawH = bounds.Height * scale;
                float x = (outputSize - drawW) / 2f;
                float y = (outputSize - drawH) / 2f;
                graphics.DrawImage(
                    source,
                    new RectangleF(x, y, drawW, drawH),
                    bounds,
                    GraphicsUnit.Pixel);
            }

            return result;
        }

        private static Rectangle GetContentBounds(Bitmap bitmap)
        {
            int minX = bitmap.Width;
            int minY = bitmap.Height;
            int maxX = 0;
            int maxY = 0;
            bool any = false;

            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    if (pixel.A < 16)
                        continue;
                    if (pixel.R < 12 && pixel.G < 12 && pixel.B < 12)
                        continue;
                    any = true;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }

            if (!any)
                return Rectangle.Empty;
            return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }
    }
}