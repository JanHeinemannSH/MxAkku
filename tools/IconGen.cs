// Draws the program icon (app.ico): a mouse whose body is the battery (MousePicture in MxAkku.cs).
// Run tools\make-icon.ps1 - it builds this file and writes app.ico plus docs\icon.png.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

static class IconGen
{
    static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

    static void Main(string[] args)
    {
        string ico = args.Length > 0 ? args[0] : "app.ico";
        string png = args.Length > 1 ? args[1] : null;

        var images = new List<byte[]>();
        foreach (int s in Sizes)
            using (var bmp = MousePicture.Draw(s, 78))
                images.Add(s >= 128 ? Png(bmp) : Dib(bmp));

        // ICO file: classic 32-bit bitmaps up to 64 px, PNG for 128 and 256 px to keep the exe small
        using (var f = new BinaryWriter(File.Create(ico)))
        {
            f.Write((short)0); f.Write((short)1); f.Write((short)Sizes.Length);
            int offset = 6 + 16 * Sizes.Length;
            for (int i = 0; i < Sizes.Length; i++)
            {
                int s = Sizes[i];
                f.Write((byte)(s >= 256 ? 0 : s)); f.Write((byte)(s >= 256 ? 0 : s));
                f.Write((byte)0); f.Write((byte)0);
                f.Write((short)1); f.Write((short)32);
                f.Write(images[i].Length); f.Write(offset);
                offset += images[i].Length;
            }
            foreach (var img in images) f.Write(img);
        }
        if (png != null) using (var big = MousePicture.Draw(256, 78)) big.Save(png, ImageFormat.Png);
        if (args.Length > 2) Sheet(args[2]);
        Console.WriteLine("Wrote " + ico);
    }

    static byte[] Png(Bitmap bmp)
    {
        using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    // 32-bit BGRA bitmap with alpha, bottom-up, followed by an all-zero AND mask.
    static byte[] Dib(Bitmap bmp)
    {
        int s = bmp.Width, maskRow = ((s + 31) / 32) * 4;
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(s * s * 4 + maskRow * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = s - 1; y >= 0; y--)
                for (int x = 0; x < s; x++)
                {
                    var c = bmp.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            w.Write(new byte[maskRow * s]);
            return ms.ToArray();
        }
    }

    // Preview of all sizes on a dark and a light background (for checking only).
    static void Sheet(string path)
    {
        int width = 20; foreach (int s in Sizes) width += s + 20;
        using (var sheet = new Bitmap(width, 2 * 296))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.FromArgb(32, 32, 32));
            using (var light = new SolidBrush(Color.FromArgb(243, 243, 243))) g.FillRectangle(light, 0, 296, width, 296);
            int x = 20;
            foreach (int s in Sizes)
            {
                using (var b = MousePicture.Draw(s, 78)) { g.DrawImageUnscaled(b, x, 20); g.DrawImageUnscaled(b, x, 316); }
                x += s + 20;
            }
            sheet.Save(path, ImageFormat.Png);
        }
    }
}
