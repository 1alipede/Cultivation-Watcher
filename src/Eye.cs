using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public enum EyeMood { Asleep, Watching, Alarm, Blind }

/// <summary>The living eye: asleep when nothing is watched, and it blinks and looks around while it watches.</summary>
public class Eye
{
    /// <summary>From closed to wide open. Few steps, so that each picture is made only once.</summary>
    public const int Steps = 6;
    static readonly Bitmap Iris = Load();
    static Bitmap Load() { using (Stream s = typeof(Eye).Assembly.GetManifestResourceStream("iris.png")) using (Bitmap b = new Bitmap(s)) return new Bitmap(b); }

    EyeMood mood = EyeMood.Asleep;
    double time, open;
    public int Open { get { return (int)Math.Round(open * Steps); } }
    /// <summary>-1 looks left, 1 looks right.</summary>
    public int Look { get; private set; }
    /// <summary>For the alarm: light and dark in turn.</summary>
    public bool Bright { get; private set; }
    public EyeMood Mood { get { return mood; } }
    /// <summary>It moves fast now, so it needs more pictures a second.</summary>
    public bool Busy { get; private set; }

    /// <summary>Goes on by some seconds. True when it looks different now.</summary>
    public bool Tick(double seconds, EyeMood now)
    {
        int before = Key;
        if (now != mood) { mood = now; time = 0; }
        time += seconds;
        double want = mood == EyeMood.Asleep ? 0 : mood == EyeMood.Blind ? .5 : mood == EyeMood.Alarm ? 1 : .84;
        // Every nine seconds: one blink, a look to each side, and later two quick blinks.
        double t = time % 9;
        if (mood == EyeMood.Watching && (Near(t, 2.6) || Near(t, 7.4) || Near(t, 7.9))) want = 0;
        Look = mood == EyeMood.Watching ? (t > 4 && t < 4.9 ? -1 : t > 5.1 && t < 6 ? 1 : 0) : 0;
        Bright = mood != EyeMood.Alarm || time % 1 < .5;
        double way = seconds * (mood == EyeMood.Asleep ? 2 : 9);
        open = open < want ? Math.Min(want, open + way) : Math.Max(want, open - way);
        Busy = Math.Abs(open - want) > .01 || mood == EyeMood.Watching && (t > 2.3 && t < 3 || t > 7.1 && t < 8.3);
        return Key != before;
    }
    static bool Near(double t, double at) { return t > at && t < at + .16; }
    public int Key { get { return ((int)mood * 100 + Open * 10 + Look + 1) * 2 + (Bright ? 1 : 0); } }

    static ColorMatrix One(float r, float g, float b, float a)
    {
        return new ColorMatrix(new[] { new[] { r, g, b, 0, 0 }, new[] { r * .3f, g * .3f, b * .3f, 0, 0 }, new[] { r, g, b, 0, 0 }, new[] { 0f, 0, 0, a, 0 }, new[] { 0f, 0, 0, 0, 1 } });
    }

    public void Draw(Graphics g, RectangleF r)
    {
        GraphicsState old = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 100, r.Height / 100);
        float wide = Open / (float)Steps, up = 50 - 62 * wide, down = 50 + 62 * wide;
        // Asleep, the lid hangs a little.
        if (Open == 0) up = down = 72;
        using (GraphicsPath hole = new GraphicsPath())
        {
            hole.AddBezier(3, 50, 26, up, 74, up, 97, 50); hole.AddBezier(97, 50, 74, down, 26, down, 3, 50);
            if (Open > 0)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(4, 6, 12))) g.FillPath(b, hole);
                GraphicsState open = g.Save();
                g.SetClip(hole);
                float x = 50 + 13 * Look;
                using (ImageAttributes look = new ImageAttributes())
                {
                    if (mood == EyeMood.Alarm) look.SetColorMatrix(Bright ? One(1, .16f, .28f, 1) : One(.6f, .08f, .16f, 1));
                    else if (mood == EyeMood.Blind) look.SetColorMatrix(One(1, .72f, .25f, 1));
                    g.DrawImage(Iris, new[] { new PointF(x - 37, 13), new PointF(x + 37, 13), new PointF(x - 37, 87) }, new RectangleF(0, 0, Iris.Width, Iris.Height), GraphicsUnit.Pixel, look);
                }
                g.FillPolygon(Brushes.White, new[] { new PointF(x, 24), new PointF(x + 9, 50), new PointF(x, 76), new PointF(x - 9, 50) });
                g.Restore(open);
            }
            Color left = Color.FromArgb(150, 226, 255), right = Color.FromArgb(255, 176, 130);
            if (mood == EyeMood.Alarm) left = right = Color.FromArgb(255, 92, 116);
            if (mood == EyeMood.Blind) left = right = Color.FromArgb(255, 205, 120);
            if (mood == EyeMood.Asleep) { left = Color.FromArgb(94, 142, 166); right = Color.FromArgb(172, 124, 100); }
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, 0), new PointF(100, 0), left, right))
            using (Pen p = new Pen(b, 7) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                if (Open > 0) g.DrawPath(p, hole);
                else
                {
                    g.DrawBezier(p, 6, 50, 26, 72, 74, 72, 94, 50);
                    p.Width = 6; g.DrawLine(p, 27, 68, 21, 79); g.DrawLine(p, 50, 72, 50, 85); g.DrawLine(p, 73, 68, 79, 79);
                }
        }
        g.Restore(old);
    }

    readonly Dictionary<int, IntPtr> made = new Dictionary<int, IntPtr>();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    /// <summary>The eye as an icon for the taskbar.</summary>
    public IntPtr ToIcon(int size)
    {
        int key = Key * 1000 + size; IntPtr h;
        if (made.TryGetValue(key, out h)) return h;
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) Draw(g, new RectangleF(0, 0, size, size));
            return made[key] = b.GetHicon();
        }
    }
    public void Free() { foreach (IntPtr h in made.Values) DestroyIcon(h); made.Clear(); }
}
