// Renders the frames of docs/demo.gif with the app's own icon painter.
// Run tools\make-demo.ps1 - it builds this file together with MxAkku.cs and calls ffmpeg.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;

static class DemoGen
{
    const int W = 760, H = 300, Bar = 96;          // all sizes at 2x scale
    const int IconPx = 32, Zoom = 2;                 // tray icon drawn at 32 px, shown 2x (pixel exact)
    static readonly Color BarColor = Color.FromArgb(28, 28, 28);

    static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : "frames";
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);

        // percent, charging, full, toast, duration (ms)
        var seq = new object[][] {
            new object[] { 100, false, false, false, 1000 },
            new object[] { 85, false, false, false, 450 },
            new object[] { 70, false, false, false, 450 },
            new object[] { 55, false, false, false, 450 },
            new object[] { 40, false, false, false, 450 },
            new object[] { 25, false, false, false, 450 },
            new object[] { 12, false, false, true, 2600 },
            new object[] { 12, true, false, false, 700 },
            new object[] { 30, true, false, false, 400 },
            new object[] { 50, true, false, false, 400 },
            new object[] { 70, true, false, false, 400 },
            new object[] { 90, true, false, false, 400 },
            new object[] { 100, false, true, false, 2000 },
        };

        var list = new StringBuilder();
        for (int i = 0; i < seq.Length; i++)
        {
            var s = seq[i];
            string name = string.Format("f{0:000}.png", i);
            using (var bmp = Frame((int)s[0], (bool)s[1], (bool)s[2], (bool)s[3]))
                bmp.Save(Path.Combine(dir, name), System.Drawing.Imaging.ImageFormat.Png);
            list.AppendLine("file '" + name + "'");
            list.AppendLine("duration " + ((int)s[4] / 1000.0).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        // the concat demuxer ignores the duration of the last entry unless the file is repeated
        list.AppendLine(string.Format("file 'f{0:000}.png'", seq.Length - 1));
        File.WriteAllText(Path.Combine(dir, "list.txt"), list.ToString());
        Console.WriteLine("Wrote " + seq.Length + " frames to " + dir);
    }

    static Bitmap Frame(int pct, bool charging, bool full, bool toast)
    {
        var bmp = new Bitmap(W, H);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // desktop wallpaper
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, W, H - Bar), Color.FromArgb(18, 42, 84), Color.FromArgb(60, 30, 90), 20f))
                g.FillRectangle(bg, 0, 0, W, H - Bar);

            // taskbar
            using (var b = new SolidBrush(BarColor)) g.FillRectangle(b, 0, H - Bar, W, Bar);
            using (var p = new Pen(Color.FromArgb(55, 55, 55), 2)) g.DrawLine(p, 0, H - Bar, W, H - Bar);

            int cy = H - Bar / 2;
            using (var ui = new Font("Segoe UI", 17f, GraphicsUnit.Pixel))
            using (var sym = new Font("Segoe Fluent Icons", 26f, GraphicsUnit.Pixel))
            using (var mdl = new Font("Segoe MDL2 Assets", 26f, GraphicsUnit.Pixel))
            using (var white = new SolidBrush(Color.FromArgb(235, 235, 235)))
            {
                var iconFont = sym.Name == "Segoe Fluent Icons" ? sym : mdl;
                var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                // clock
                g.DrawString("2:32 PM", ui, white, new RectangleF(W - 130, cy - 24, 120, 24), center);
                g.DrawString("12/14/2026", ui, white, new RectangleF(W - 130, cy, 120, 24), center);

                // system icons: Wi-Fi, volume
                g.DrawString("", iconFont, white, new RectangleF(W - 230, cy - 20, 44, 40), center);
                g.DrawString("", iconFont, white, new RectangleF(W - 186, cy - 20, 44, 40), center);

                // MxAkku tray icon, hover highlight
                int ix = W - 320, iy = cy - IconPx * Zoom / 2;
                using (var hl = new SolidBrush(Color.FromArgb(48, 48, 48)))
                using (var path = Rounded(new Rectangle(ix - 10, iy - 10, IconPx * Zoom + 20, IconPx * Zoom + 20), 8))
                    g.FillPath(hl, path);
                using (var icon = IconPainter.Draw(IconPx, pct, charging, false))
                {
                    var old = g.InterpolationMode; var oldOff = g.PixelOffsetMode;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(icon, ix, iy, IconPx * Zoom, IconPx * Zoom);
                    g.InterpolationMode = old; g.PixelOffsetMode = oldOff;
                }

                // overflow chevron
                g.DrawString("", iconFont, white, new RectangleF(ix - 64, cy - 20, 44, 40), center);

                // tooltip above the tray icon
                string state = charging ? " (charging)" : full ? " (full)" : "";
                string tip1 = "MX Master 3S: " + pct + " %" + state, tip2 = "Updated: 2:32 PM";
                using (var tf = new Font("Segoe UI", 18f, GraphicsUnit.Pixel))
                {
                    var s1 = g.MeasureString(tip1, tf); var s2 = g.MeasureString(tip2, tf);
                    int tw = (int)Math.Max(s1.Width, s2.Width) + 28, th = 64;
                    int tx = Math.Min(W - tw - 10, ix + IconPx - tw / 2), ty = H - Bar - th - 14;
                    var r = new Rectangle(tx, ty, tw, th);
                    using (var path = Rounded(r, 8))
                    using (var fill = new SolidBrush(Color.FromArgb(44, 44, 44)))
                    using (var border = new Pen(Color.FromArgb(80, 80, 80), 2))
                    { g.FillPath(fill, path); g.DrawPath(border, path); }
                    g.DrawString(tip1, tf, white, tx + 14, ty + 8);
                    using (var grey = new SolidBrush(Color.FromArgb(180, 180, 180))) g.DrawString(tip2, tf, grey, tx + 14, ty + 33);
                }

                // notifications: low battery warning, and the full charge notice added in v1.3.0
                if (toast)
                    Toast(g, iconFont, white, "\uE7BA", Color.FromArgb(252, 225, 0),
                        "Battery low", "MX Master 3S: " + pct + " % left. Please charge soon.");
                else if (full)
                    Toast(g, iconFont, white, "\uE946", Color.FromArgb(76, 194, 255),
                        "Fully charged", "MX Master 3S: 100 %. You can unplug the cable.");
            }
        }
        return bmp;
    }

    // Draws a notification box that grows with its text, so no line runs past the border
    static void Toast(Graphics g, Font iconFont, Brush white, string glyph, Color glyphColor, string title, string text)
    {
        using (var tb = new Font("Segoe UI Semibold", 19f, GraphicsUnit.Pixel))
        using (var tf = new Font("Segoe UI", 17f, GraphicsUnit.Pixel))
        using (var grey = new SolidBrush(Color.FromArgb(200, 200, 200)))
        {
            var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            float textW = Math.Max(g.MeasureString(title, tb).Width, g.MeasureString(text, tf).Width);
            int w = Math.Min(W - 48, Math.Max(380, (int)Math.Ceiling(textW) + 60 + 20));
            var r = new Rectangle(24, 22, w, 92);
            using (var path = Rounded(r, 10))
            using (var fill = new SolidBrush(Color.FromArgb(40, 40, 40)))
            using (var border = new Pen(Color.FromArgb(75, 75, 75), 2))
            { g.FillPath(fill, path); g.DrawPath(border, path); }
            using (var gb = new SolidBrush(glyphColor))
                g.DrawString(glyph, iconFont, gb, new RectangleF(r.X + 12, r.Y + 14, 40, 40), center);
            g.DrawString(title, tb, white, r.X + 60, r.Y + 16);
            g.DrawString(text, tf, grey, r.X + 60, r.Y + 50);
        }
    }

    static GraphicsPath Rounded(Rectangle r, int rad)
    {
        var p = new GraphicsPath(); int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
}
