using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using OpenLock;

internal static class IcoWriter
{
    private static int Main(string[] args)
    {
        if (args == null || args.Length < 2) return 1;
        try
        {
            using (var source = new Bitmap(args[0]))
                Write(source, args[1], new[] { 16, 32, 48, 256 });
            return 0;
        }
        catch
        {
            return 1;
        }
    }

    private static void Write(Bitmap source, string path, int[] sizes)
    {
        var images = new List<byte[]>();
        foreach (int size in sizes)
        {
            using (Bitmap square = LogoSquare.FitSquare(source, size))
            {
                if (square != null)
                    images.Add(GetDibBytes(square));
            }
        }

        using (var fs = File.Create(path))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int i = 0; i < sizes.Length; i++)
            {
                int size = sizes[i];
                byte[] data = images[i];
                w.Write((byte)(size >= 256 ? 0 : size));
                w.Write((byte)(size >= 256 ? 0 : size));
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((short)1);
                w.Write((short)32);
                w.Write(data.Length);
                w.Write(offset);
                offset += data.Length;
            }
            foreach (byte[] data in images)
                w.Write(data);
        }
    }

    private static byte[] GetDibBytes(Bitmap bitmap)
    {
        int w = bitmap.Width;
        int h = bitmap.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int raw = w * h * 4;
            var buffer = new byte[raw];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buffer, 0, raw);
            using (var ms = new MemoryStream(40 + raw))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(40);
                bw.Write(w);
                bw.Write(h * 2);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(0);
                bw.Write(raw);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                for (int y = h - 1; y >= 0; y--)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4;
                        bw.Write(buffer[i]);
                        bw.Write(buffer[i + 1]);
                        bw.Write(buffer[i + 2]);
                        bw.Write(buffer[i + 3]);
                    }
                int maskRow = ((w + 31) / 32) * 4;
                bw.Write(new byte[maskRow * h]);
                return ms.ToArray();
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}