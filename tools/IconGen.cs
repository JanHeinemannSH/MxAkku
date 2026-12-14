// Draws the program icon (app.ico): a mouse with a green battery badge.
// Run tools\make-icon.ps1 - it builds this file and writes app.ico plus docs\icon.png.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
            using (var bmp = Draw(s))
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
        if (png != null) using (var big = Draw(256)) big.Save(png, ImageFormat.Png);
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
                using (var b = Draw(s)) { g.DrawImageUnscaled(b, x, 20); g.DrawImageUnscaled(b, x, 316); }
                x += s + 20;
            }
            sheet.Save(path, ImageFormat.Png);
        }
    }

    static GraphicsPath Rounded(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    public static Bitmap Draw(int s)
    {
        var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        float k = s / 256f;
        bool tiny = s <= 24;
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // mouse body
            var body = new RectangleF(40 * k, 8 * k, 136 * k, 212 * k);
            using (var path = Rounded(body, 68 * k))
            {
                using (var fill = new LinearGradientBrush(body, Color.FromArgb(92, 96, 104), Color.FromArgb(38, 40, 46), 90f))
                    g.FillPath(fill, path);
                using (var edge = new Pen(Color.FromArgb(150, 155, 165), Math.Max(1f, 6 * k)))
                    g.DrawPath(edge, path);
            }
            if (!tiny)
            {
                // button split and scroll wheel
                using (var line = new Pen(Color.FromArgb(150, 155, 165), Math.Max(1f, 5 * k)))
                    g.DrawLine(line, 108 * k, 12 * k, 108 * k, 82 * k);
                using (var wheel = Rounded(new RectangleF(96 * k, 34 * k, 24 * k, 44 * k), 12 * k))
                using (var wb = new SolidBrush(Color.FromArgb(205, 210, 220)))
                    g.FillPath(wb, wheel);
            }

            // battery badge, bottom right
            // on tiny icons the battery is the part that must stay readable, so it gets bigger
            float bx = (tiny ? 56 : 100) * k, by = (tiny ? 124 : 150) * k;
            float bw = (tiny ? 176 : 132) * k, bh = (tiny ? 112 : 82) * k;
            float nubW = (tiny ? 18 : 14) * k, nubH = (tiny ? 48 : 34) * k;
            var outer = new RectangleF(bx, by, bw, bh);
            using (var ring = Rounded(RectangleF.Inflate(outer, 10 * k, 10 * k), 22 * k))
            using (var cut = new SolidBrush(Color.FromArgb(24, 24, 28)))
                g.FillPath(cut, ring);  // dark ring separates badge from the mouse
            var green = Color.FromArgb(126, 200, 60);
            using (var frame = Rounded(outer, 14 * k))
            using (var pen = new Pen(green, Math.Max(1.5f, 12 * k)))
                g.DrawPath(pen, frame);
            using (var gb = new SolidBrush(green))
            {
                g.FillRectangle(gb, bx + bw + 4 * k, by + (bh - nubH) / 2, nubW, nubH);
                if (tiny)
                    g.FillRectangle(gb, bx + 16 * k, by + 16 * k, bw - 32 * k, bh - 32 * k);
                else
                {
                    float pad = 18 * k, gap = 8 * k;
                    float w = (bw - 2 * pad - 3 * gap) / 4;
                    for (int i = 0; i < 4; i++)
                        g.FillRectangle(gb, bx + pad + i * (w + gap), by + pad, w, bh - 2 * pad);
                }
            }
        }
        return bmp;
    }
}
