using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Ink
{
    public static readonly Color Back = Color.FromArgb(9, 12, 17), Panel = Color.FromArgb(17, 22, 31), Line = Color.FromArgb(38, 47, 62),
        Text = Color.FromArgb(232, 239, 247), Dim = Color.FromArgb(132, 146, 166),
        Qi = Color.FromArgb(79, 216, 255), Physique = Color.FromArgb(255, 112, 61), Bad = Color.FromArgb(255, 58, 88), Warn = Color.FromArgb(255, 190, 82);

    public static Font Font(float size, bool bold = false) { return new Font(bold ? "Bahnschrift SemiBold" : "Bahnschrift", size, FontStyle.Regular, GraphicsUnit.Pixel); }
    public static Color Fade(Color c, double a) { return Color.FromArgb((int)Math.Max(0, Math.Min(255, 255 * a)), c); }

    /// <summary>A box with two cut corners.</summary>
    public static GraphicsPath Cut(RectangleF r, float c)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddPolygon(new[] { new PointF(r.Left + c, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right, r.Bottom - c), new PointF(r.Right - c, r.Bottom), new PointF(r.Left, r.Bottom), new PointF(r.Left, r.Top + c) });
        return p;
    }

    /// <summary>Text with space between the letters. `align`: 0 starts at x, .5 has its middle there, 1 ends there.</summary>
    public static void Spaced(Graphics g, string text, Font f, Color c, float x, float y, float gap, float align)
    {
        using (StringFormat s = new StringFormat(StringFormat.GenericTypographic))
        using (SolidBrush b = new SolidBrush(c))
        {
            s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            float[] w = text.Select(l => g.MeasureString(l.ToString(), f, PointF.Empty, s).Width).ToArray();
            x -= (w.Sum() + gap * (text.Length - 1)) * align;
            for (int n = 0; n < text.Length; n++) { g.DrawString(text[n].ToString(), f, b, x, y, s); x += w[n] + gap; }
        }
    }

    public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
}

/// <summary>A button with cut corners that lights up. Works with the keyboard like any other.</summary>
class GlowButton : Button
{
    public Color Glow = Ink.Qi;
    public bool Strong;
    readonly float k;
    bool over, down;
    public GlowButton(float k)
    {
        this.k = k;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat; BackColor = Ink.Back; Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        RectangleF r = new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k);
        using (GraphicsPath p = Ink.Cut(r, 10 * k))
        using (LinearGradientBrush fill = new LinearGradientBrush(ClientRectangle, Ink.Fade(Glow, Strong ? (down ? .55 : over ? .95 : .82) : over ? .22 : .07), Ink.Fade(Glow, Strong ? (over ? .7 : .5) : .03), 20f))
        using (Pen line = new Pen(Ink.Fade(Glow, over || Focused ? 1 : .55), (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(fill, p); g.DrawPath(line, p);
        }
        using (Font f = Ink.Font(15 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, Strong && Glow != Ink.Bad ? Color.FromArgb(6, 10, 14) : Ink.Text, Width / 2f, (Height - f.Height) / 2f + k, 2 * k, .5f);
    }
}

/// <summary>An on and off switch in a box, with a few words in it.</summary>
class Toggle : CheckBox
{
    readonly float k;
    public Color Glow = Ink.Qi;
    string words = "";
    /// <summary>What it says while it is on, after "ON".</summary>
    public string Words { set { if (words != value) { words = value; Invalidate(); } } }
    public Toggle(float k)
    {
        this.k = k; AutoSize = false; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        using (GraphicsPath p = Ink.Cut(new RectangleF(k, k, Width - 2 * k, Height - 2 * k), 8 * k)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Focused ? Glow : Ink.Line, k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        float y = Height / 2f, x = Checked ? 38 * k : 18 * k;
        using (Pen back = new Pen(Checked ? Ink.Fade(Glow, .45) : Ink.Line, 12 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(back, 18 * k, y, 38 * k, y);
        using (SolidBrush b = new SolidBrush(Checked ? Glow : Ink.Dim)) g.FillPolygon(b, new[] { new PointF(x, y - 9 * k), new PointF(x + 9 * k, y), new PointF(x, y + 9 * k), new PointF(x - 9 * k, y) });
        using (Font f = Ink.Font(14 * k, true)) Ink.Spaced(g, Checked ? "ON" : "OFF", f, Checked ? Ink.Text : Ink.Dim, 58 * k, y - f.Height / 2f + k, k, 0);
        if (Checked && words != "") using (Font f = Ink.Font(12 * k)) Ink.Spaced(g, words, f, Ink.Dim, Width - 10 * k, y - f.Height / 2f + k, .4f * k, 1);
    }
}

/// <summary>Chooses a number. With the mouse, or with the arrow keys.</summary>
class Slider : Control
{
    readonly int Least, Most, step;
    readonly string unit;
    readonly float k;
    int number;
    public Color Glow = Ink.Qi;
    public Slider(float k, int least, int most, int step, string unit)
    {
        this.k = k; Least = number = least; Most = most; this.step = step; this.unit = unit; TabStop = true; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
    }
    public event Action Moved;
    public int Number { get { return number; } set { number = Math.Max(Least, Math.Min(Most, value)); Invalidate(); if (Moved != null) Moved(); } }
    float Left0 { get { return 9 * k; } }
    float Long { get { return Width - 78 * k; } }
    void Go(int x) { Number = (int)Math.Round((Least + (Most - Least) * (x - Left0) / Long) / step) * step; }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); Go(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Go(e.X); base.OnMouseMove(e); }
    protected override bool IsInputKey(Keys key) { return key == Keys.Left || key == Keys.Right || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left) Number -= step; if (e.KeyCode == Keys.Right) Number += step; base.OnKeyDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float y = Height / 2f, x = Left0 + Long * (number - Least) / (Most - Least);
        Color c = Enabled ? Glow : Ink.Dim;
        using (Pen back = new Pen(Ink.Line, 4 * k)) g.DrawLine(back, Left0, y, Left0 + Long, y);
        using (Pen on = new Pen(c, 4 * k)) g.DrawLine(on, Left0, y, x, y);
        using (SolidBrush halo = new SolidBrush(Ink.Fade(c, Focused ? .4 : .2))) g.FillEllipse(halo, x - 9 * k, y - 9 * k, 18 * k, 18 * k);
        using (SolidBrush dot = new SolidBrush(Ink.Text)) g.FillPolygon(dot, new[] { new PointF(x, y - 7 * k), new PointF(x + 7 * k, y), new PointF(x, y + 7 * k), new PointF(x - 7 * k, y) });
        using (Font f = Ink.Font(17 * k, true)) Ink.Spaced(g, number + unit, f, Enabled ? Ink.Text : Ink.Dim, Width - 2 * k, y - f.Height / 2f + k, 0, 1);
    }
}

public class App : Form
{
    const int W = 440, H = 754;
    static readonly PointF Core = new PointF(220, 184);

    readonly Settings settings = new Settings(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
    readonly TextBox link = new TextBox { UseSystemPasswordChar = true, AccessibleName = "Webhook link" }, ping = new TextBox { AccessibleName = "Your Discord ID" };
    readonly Slider seconds, minutes;
    readonly Toggle afk;
    readonly GlowButton start, test;
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 50 };
    readonly float k;
    Bitmap ground, shade;
    /// <summary>The real time since the last tick. Windows is often late.</summary>
    readonly Stopwatch since = Stopwatch.StartNew();
    /// <summary>The eye as the window shows it.</summary>
    int eyeShown;
    Runner runner;

    State state;
    string note = "Press Start when you begin to train.";
    bool noteGood = true;
    DateTime began;
    /// <summary>The newest looks, and if each one showed a gain.</summary>
    readonly List<bool> looks = new List<bool>();
    int seenCount, lookCount;
    double turn, flash;
    readonly Eye eye = new Eye();

    public App()
    {
        using (Graphics g = CreateGraphics()) k = Math.Min(g.DpiX / 96f, Screen.PrimaryScreen.WorkingArea.Height / (float)(H + 10));
        Text = "Cultivation Watcher"; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ink.Back; DoubleBuffered = true; ClientSize = new Size(P(W), P(H));
        // Room for one picture of the whole window, so that Windows does not make a new one each time.
        BufferedGraphicsManager.Current.MaximumBuffer = new Size(ClientSize.Width + 1, ClientSize.Height + 1);
        using (Stream s = typeof(App).Assembly.GetManifestResourceStream("icon.ico")) Icon = new Icon(s);
        seconds = new Slider(k, 15, 300, 5, " s") { AccessibleName = "Seconds without a gain before the alert" };
        minutes = new Slider(k, AntiAfk.Least, AntiAfk.Most, 1, " min") { AccessibleName = "Minutes between two clicks" };
        afk = new Toggle(k) { AccessibleName = "Anti AFK" };
        start = new GlowButton(k) { Text = "Start", Strong = true };
        test = new GlowButton(k) { Text = "Send a Test" };
        foreach (TextBox t in new[] { link, ping }) { t.BorderStyle = BorderStyle.None; t.BackColor = Ink.Panel; t.ForeColor = Ink.Text; t.Font = Ink.Font(15 * k); }
        Place(link, 34, 519, 372, 20); Place(ping, 34, 583, 162, 20); Place(seconds, 226, 573, 192, 38);
        Place(afk, 22, 639, 186, 36); Place(minutes, 226, 637, 192, 38);
        Place(start, 22, 692, 226, 44); Place(test, 256, 692, 162, 44);
        Controls.AddRange(new Control[] { link, ping, seconds, afk, minutes, start, test });
        link.Text = settings.Link; ping.Text = settings.Ping; seconds.Number = settings.Seconds; afk.Checked = settings.Afk; minutes.Number = settings.Minutes; TopMost = settings.OnTop;
        afk.CheckedChanged += (s, e) => KeepAwake(true);
        minutes.Moved += () => KeepAwake(false);
        minutes.Leave += (s, e) => KeepAwake(true); minutes.MouseUp += (s, e) => KeepAwake(true);
        start.Click += (s, e) => Toggle();
        test.Click += (s, e) => TryOut();
        FormClosing += (s, e) => { clock.Stop(); if (runner != null) runner.Stop(); };
        Disposed += (s, e) => { clock.Dispose(); if (runner != null) runner.Stop(); eye.Free(); tip.Dispose(); if (ground != null) ground.Dispose(); if (shade != null) shade.Dispose(); };
        clock.Tick += (s, e) => Tick();
        clock.Start();
        ActiveControl = start;
    }

    void Tick() { double past = Math.Min(1, since.Elapsed.TotalSeconds); since.Restart(); Go(past); }

    /// <summary>Goes on by some seconds, and draws only what changed and can be seen.</summary>
    void Go(double past)
    {
        bool hidden = WindowState == FormWindowState.Minimized, on = runner != null || state != null;
        if (eye.Tick(past, state != null && state.Alarm ? (state.View == View.Minimized ? EyeMood.Blind : EyeMood.Alarm) : on ? EyeMood.Watching : EyeMood.Asleep))
        {
            // On the taskbar too: 1 is the large icon, 0 the small one.
            SendMessage(Handle, 0x80, (IntPtr)1, eye.ToIcon(SystemInformation.IconSize.Width));
            SendMessage(Handle, 0x80, IntPtr.Zero, eye.ToIcon(SystemInformation.SmallIconSize.Width));
        }
        Rectangle face = Area(6, 4, 38, 38), ring = Area(80, 46, 280, 278);
        if (!hidden && eye.Key != eyeShown && Seen(face)) { eyeShown = eye.Key; Invalidate(face); }
        // As much as .88 for each twentieth of a second.
        flash *= Math.Pow(.88, past * 20);
        bool moves = !hidden && (on || eye.Busy || Active) && Seen(ring);
        if (moves) { turn += past; Invalidate(ring); }
        // About 30 pictures a second while something moves, and few looks while nobody sees it.
        int next = moves ? 30 : eye.Busy ? 50 : 200;
        if (clock.Interval != next) clock.Interval = next;
    }

    internal virtual bool Active { get { return ActiveForm == this; } }

    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int kind);
    /// <summary>False when other windows cover this whole part, so nobody would see it move.</summary>
    internal virtual bool Seen(Rectangle part)
    {
        for (int n = 0; n < 25; n++)
            if (GetAncestor(WindowFromPoint(PointToScreen(new Point(part.X + part.Width * (1 + 2 * (n % 5)) / 10, part.Y + part.Height * (1 + 2 * (n / 5)) / 10))), 2) == Handle) return true;
        return false;
    }

    int P(float n) { return (int)Math.Round(n * k); }
    Rectangle Area(float x, float y, float w, float h) { return new Rectangle(P(x), P(y), P(w), P(h)); }
    void Place(Control c, float x, float y, float w, float h) { c.Bounds = Area(x, y, w, h); }

    // ---- The window itself: no Windows frame, but it moves, minimizes and has a shadow like any other.

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.Style |= 0x20000 | 0x80000; p.ClassStyle |= 0x20000; return p; } }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Round corners, on Windows 11.
        try { int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch (Exception) { }
    }
    static readonly RectangleF Pin0 = new RectangleF(320, 6, 34, 32), Hide0 = new RectangleF(358, 6, 34, 32), Close0 = new RectangleF(396, 6, 34, 32);
    int over;
    int At(Point p) { PointF q = new PointF(p.X / k, p.Y / k); return Hide0.Contains(q) ? 1 : Close0.Contains(q) ? 2 : Pin0.Contains(q) ? 3 : 0; }
    protected override void OnMouseMove(MouseEventArgs e) { int now = At(e.Location); if (now != over) { over = now; tip.SetToolTip(this, now == 3 ? (TopMost ? "Stays on top. Click to stop that." : "Stay on top of other windows") : now == 1 ? "Minimize" : now == 2 ? "Close" : ""); Invalidate(Area(314, 0, 126, 44)); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { over = 0; Invalidate(Area(314, 0, 126, 44)); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && At(e.Location) == 0) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        int at = e.Button == MouseButtons.Left ? At(e.Location) : 0;
        base.OnMouseUp(e);
        if (at == 1) WindowState = FormWindowState.Minimized; else if (at == 2) Close(); else if (at == 3) Pin();
    }
    readonly ToolTip tip = new ToolTip();
    void Pin()
    {
        settings.OnTop = TopMost = !TopMost;
        try { settings.Save(); } catch (Exception e) { Note("Could not save: " + e.Message, false); }
        Invalidate(Area(314, 0, 126, 44));
    }

    // ---- Drawing

    Color Mood()
    {
        if (state == null) return runner == null ? Ink.Dim : Ink.Qi;
        if (state.Alarm) return state.View == View.Minimized ? Ink.Warn : Ink.Bad;
        return state.Kind == "Physique" ? Ink.Physique : Ink.Qi;
    }

    /// <summary>What never changes, drawn only once.</summary>
    Bitmap Ground()
    {
        Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            Ink.Smooth(g); g.Clear(Ink.Back); g.ScaleTransform(k, k);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(Core.X - 260, Core.Y - 230, 520, 460);
                using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = Color.FromArgb(255, 24, 33, 47), SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
            }
            using (Pen grid = new Pen(Ink.Fade(Ink.Dim, .05), 1)) { for (int x = 20; x < W; x += 20) g.DrawLine(grid, x, 44, x, 350); for (int y = 44; y < 350; y += 20) g.DrawLine(grid, 0, y, W, y); }
            using (Font f = new Font("Microsoft YaHei", 128, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush c = new SolidBrush(Ink.Fade(Ink.Text, .035)))
            using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("修", f, c, new RectangleF(Core.X - 110, Core.Y - 110, 220, 220), mid);
            using (Pen line = new Pen(Ink.Line, 1)) { g.DrawLine(line, 0, 44, W, 44); g.DrawLine(line, 22, 488, W - 22, 488); }
            using (Font f = Ink.Font(14, true)) Ink.Spaced(g, "CULTIVATION WATCHER", f, Ink.Text, 46, 14, 2.6f, 0);
            using (Font f = Ink.Font(11))
            {
                Ink.Spaced(g, "WEBHOOK LINK", f, Ink.Dim, 22, 496, 1.4f, 0);
                Ink.Spaced(g, "DISCORD ID TO PING", f, Ink.Dim, 22, 560, 1.4f, 0);
                Ink.Spaced(g, "ALERT AFTER", f, Ink.Dim, 232, 560, 1.4f, 0);
                Ink.Spaced(g, "ANTI AFK", f, Ink.Dim, 22, 624, 1.4f, 0);
                Ink.Spaced(g, "RIGHT-CLICK EVERY", f, Ink.Dim, 232, 624, 1.4f, 0);
            }
            foreach (RectangleF r in new[] { new RectangleF(22, 511, 396, 36), new RectangleF(22, 575, 186, 36) })
                using (GraphicsPath p = Ink.Cut(r, 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); }
        }
        return b;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (ground == null) ground = Ground();
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(ground, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        Color mood = Mood();
        if (e.ClipRectangle.Top < P(44)) Bar(g);
        if (e.ClipRectangle.IntersectsWith(Area(80, 46, 280, 278))) Ring(g, mood);
        if (e.ClipRectangle.Bottom > P(326)) Facts(g, mood);
    }

    /// <summary>Soft and dark, so that the letters stand out from the sign and the sparks. Slow to draw, so it is drawn only once.</summary>
    void Shade(Graphics g)
    {
        const float R = 88; int x = (int)((Core.X - R) * k) - 1, y = (int)((Core.Y - R) * k) - 1, size = (int)(2 * R * k) + 4;
        if (shade == null)
        {
            shade = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics to = Graphics.FromImage(shade)) using (GraphicsPath p = new GraphicsPath())
            {
                Ink.Smooth(to); to.TranslateTransform(-x, -y); to.ScaleTransform(k, k); p.AddEllipse(Round(R));
                using (PathGradientBrush b = new PathGradientBrush(p) { CenterColor = Ink.Fade(Ink.Back, .8), SurroundColors = new[] { Ink.Fade(Ink.Back, 0) } }) to.FillPath(b, p);
            }
        }
        GraphicsState old = g.Save(); g.ResetTransform(); g.PixelOffsetMode = PixelOffsetMode.None;
        g.DrawImage(shade, new Rectangle(x, y, size, size), 0, 0, size, size, GraphicsUnit.Pixel); g.Restore(old);
    }

    void Bar(Graphics g)
    {
        eye.Draw(g, new RectangleF(10, 7, 30, 30));
        foreach (int n in new[] { 1, 2, 3 })
            if (over == n) using (SolidBrush b = new SolidBrush(n == 2 ? Ink.Fade(Ink.Bad, .8) : Ink.Line)) g.FillRectangle(b, n == 1 ? Hide0 : n == 2 ? Close0 : Pin0);
        // A pin: upright and bright while the window stays on top, otherwise tilted and dim.
        GraphicsState old = g.Save();
        g.TranslateTransform(337, 22); g.RotateTransform(TopMost ? 0 : 40);
        Color c = TopMost ? (Mood() == Ink.Dim ? Ink.Qi : Mood()) : over == 3 ? Ink.Text : Ink.Dim;
        using (SolidBrush b = new SolidBrush(c)) using (Pen p = new Pen(c, 1.6f))
        {
            g.FillPolygon(b, new[] { new PointF(-4, -8), new PointF(4, -8), new PointF(3, -2), new PointF(6, 2), new PointF(-6, 2), new PointF(-3, -2) });
            g.DrawLine(p, 0, 2, 0, 9);
        }
        g.Restore(old);
        using (Pen p = new Pen(Ink.Text, 1.5f)) { g.DrawLine(p, 369, 23, 381, 23); g.DrawLine(p, 407, 16, 419, 28); g.DrawLine(p, 419, 16, 407, 28); }
    }

    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }

    /// <summary>The ring is full right after a gain, and empty when the alert goes out.</summary>
    void Ring(Graphics g, Color mood)
    {
        bool on = runner != null || state != null, alarm = state != null && state.Alarm;
        double quiet = state == null ? 0 : (DateTime.Now - state.LastGain).TotalSeconds;
        double left = !on ? 0 : state == null ? 1 : alarm ? 0 : Math.Max(0, 1 - quiet / seconds.Number);
        double beat = .5 + .5 * Math.Sin(turn * (alarm ? 6 : 2));

        using (Pen bold = new Pen(Ink.Fade(mood, .7), 2)) using (Pen thin = new Pen(Ink.Fade(mood, .28), 1)) for (int n = 0; n < 72; n++)
        {
            double a = n * Math.PI / 36 + turn * (on ? .12 : .03); float far = n % 6 == 0 ? 134 : 129;
            g.DrawLine(n % 6 == 0 ? bold : thin, Core.X + 124 * (float)Math.Cos(a), Core.Y + 124 * (float)Math.Sin(a), Core.X + far * (float)Math.Cos(a), Core.Y + far * (float)Math.Sin(a));
        }
        using (Pen back = new Pen(Color.FromArgb(26, 33, 45), 11)) g.DrawEllipse(back, Round(108));
        float sweep = (float)(360 * left);
        if (alarm) using (Pen p = new Pen(Ink.Fade(mood, .25 + .6 * beat), 11)) g.DrawEllipse(p, Round(108));
        if (sweep > 1)
        {
            foreach (int wide in new[] { 34, 26, 19 }) using (Pen glow = new Pen(Ink.Fade(mood, .06 + .05 * beat + .12 * flash), wide)) g.DrawArc(glow, Round(108), -90, sweep);
            using (Pen p = new Pen(mood, 11)) g.DrawArc(p, Round(108), -90, sweep);
            using (Pen p = new Pen(Ink.Fade(Color.White, .55), 2)) g.DrawArc(p, Round(111), -90, sweep);
            double end = (sweep - 90) * Math.PI / 180;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, Core.X + 108 * (float)Math.Cos(end) - 4, Core.Y + 108 * (float)Math.Sin(end) - 4, 8, 8);
        }
        using (Pen p = new Pen(Ink.Fade(mood, on ? .5 : .25), 1.5f)) for (int n = 0; n < 3; n++) g.DrawArc(p, Round(94), (float)(-turn * 22 + n * 120), 62);
        // Energy that flows into the core while the gains come.
        if (on && !alarm) for (int n = 0; n < 16; n++)
        {
            double way = (turn * .35 + n * .618) % 1, a = n * 2.4 + way * 2.6; float r = (float)(90 - 62 * way), size = (float)(1 + 2.4 * way);
            using (SolidBrush b = new SolidBrush(Ink.Fade(mood, .75 * Math.Sin(way * Math.PI)))) g.FillEllipse(b, Core.X + r * (float)Math.Cos(a) - size, Core.Y + r * (float)Math.Sin(a) - size, 2 * size, 2 * size);
        }
        if (flash > .03) using (Pen p = new Pen(Ink.Fade(mood, flash * .8), 2)) g.DrawEllipse(p, Round((float)(116 + 20 * (1 - flash))));

        string big = !on ? "IDLE" : state == null ? "LINKING" : alarm ? (state.View == View.Closed ? "NO GAME" : state.View == View.Minimized ? "NO VIEW" : "STOPPED") : state.Gain == null ? (state.Seen || state.Kind != null ? "TRAINING" : "WAITING") : state.Gain.Split(' ')[0];
        string small = !on ? "NOT WATCHING" : state == null ? "FINDING THE GAME" : alarm ? "FOR " + Long(quiet) : state.Kind == null ? (state.Seen ? "GAIN SEEN" : "FOR A GAIN") : state.Kind.ToUpperInvariant();
        Shade(g);
        float fit = big.Length > 8 ? 30 : 35;
        using (Font f = Ink.Font(fit, true)) Ink.Spaced(g, big, f, !on ? Ink.Dim : alarm ? mood : Ink.Text, Core.X, Core.Y - 32, 0, .5f);
        using (Font f = Ink.Font(13, true)) Ink.Spaced(g, small, f, mood, Core.X, Core.Y + 10, 3, .5f);
        if (on && !alarm && state != null && state.Gain != null) using (Font f = Ink.Font(12)) Ink.Spaced(g, quiet < 3 ? "NOW" : Long(quiet) + " AGO", f, Ink.Dim, Core.X, Core.Y + 32, 1, .5f);
    }

    static string Long(double s) { return s < 60 ? (int)s + " S" : s < 3600 ? (int)(s / 60) + " MIN" : (int)(s / 3600) + " H " + (int)(s / 60) % 60 + " MIN"; }

    void Facts(Graphics g, Color mood)
    {
        using (Font f = Ink.Font(14)) using (SolidBrush b = new SolidBrush(noteGood ? Ink.Text : Ink.Bad))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(note, f, b, new RectangleF(22, 330, W - 44, 40), mid);

        // The newest look is on the right.
        const int Bars = 66;
        for (int n = 0; n < Bars; n++)
        {
            int i = looks.Count - Bars + n; bool any = i >= 0, hit = any && looks[i];
            using (SolidBrush b = new SolidBrush(!any ? Ink.Fade(Ink.Line, .6) : hit ? Ink.Fade(mood, .35 + .65 * n / Bars) : Ink.Fade(Ink.Bad, .6)))
            { float h = hit ? 22 : any ? 8 : 4; g.FillRectangle(b, 22 + n * 6, 400 - h, 4, h); }
        }
        string[] name = { "SESSION", "LOOKS WITH A GAIN", "ALERTS" };
        TimeSpan t = lookCount == 0 ? TimeSpan.Zero : DateTime.Now - began;
        string[] value = { (int)t.TotalHours + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00"), lookCount == 0 ? "–" : 100 * seenCount / lookCount + "%", state == null ? "0" : state.Alerts.ToString() };
        for (int n = 0; n < 3; n++)
        {
            RectangleF r = new RectangleF(22 + n * 134, 416, 128, 56);
            using (GraphicsPath p = Ink.Cut(r, 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); }
            using (Font f = Ink.Font(10)) Ink.Spaced(g, name[n], f, Ink.Dim, r.X + 10, r.Y + 8, .6f, 0);
            using (Font f = Ink.Font(21, true)) Ink.Spaced(g, value[n], f, n == 2 && value[n] != "0" ? Ink.Bad : Ink.Text, r.X + 10, r.Y + 24, 0, 0);
        }
    }

    // ---- What the buttons do

    void Show(State s)
    {
        state = s; note = s.Text; noteGood = !s.Alerted && s.Text.IndexOf("Could not") < 0;
        if (lookCount == 0) began = DateTime.Now;
        lookCount++; if (s.Seen) { seenCount++; flash = 1; }
        looks.Add(s.Seen); if (looks.Count > 100) looks.RemoveAt(0);
        start.Glow = Ink.Bad; test.Glow = seconds.Glow = minutes.Glow = afk.Glow = Mood(); afk.Invalidate(); minutes.Invalidate(); Countdown(s); test.Invalidate(); start.Invalidate(); seconds.Invalidate();
        Invalidate();
    }

    /// <summary>For a picture of the window: as if it had watched for a while.</summary>
    public void Preview(State s)
    {
        for (int n = 0; n < 60; n++) Show(new State { Seen = s.Alerted ? n < 38 : n % 13 != 5, Kind = s.Kind, LastGain = DateTime.Now });
        Show(s); began = DateTime.Now.AddMinutes(-83); start.Text = "Stop"; flash = s.Seen ? .5 : 0; for (int n = 0; n < 20; n++) Go(.05); turn = 4.3; since.Restart();
    }

    /// <summary>Works at once, also in the middle of watching. `save`: also for the next time.</summary>
    void KeepAwake(bool save)
    {
        if (runner != null) runner.Afk.Set(DateTime.Now, afk.Checked, minutes.Number);
        Countdown(null);
        if (!save || settings.Afk == afk.Checked && settings.Minutes == minutes.Number) return;
        settings.Afk = afk.Checked; settings.Minutes = minutes.Number;
        try { settings.Save(); } catch (Exception e) { Note("Could not save: " + e.Message, false); }
    }

    void Countdown(State s)
    {
        DateTime? next = s != null ? s.NextClick : runner != null ? runner.Afk.Next : null;
        TimeSpan left = next == null ? TimeSpan.Zero : next.Value - DateTime.Now;
        afk.Words = next == null ? "" : s != null && s.ClickFails ? "CANNOT CLICK" : left.Ticks <= 0 ? "WAITING" : "NEXT " + (int)left.TotalMinutes + ":" + left.Seconds.ToString("00");
    }

    void Note(string text, bool good) { note = text; noteGood = good; Invalidate(); }

    void Later(Action what)
    {
        try { if (IsHandleCreated) BeginInvoke(what); }
        catch (InvalidOperationException) { /* The window is closing. */ }
    }

    /// <summary>Saves what is typed, or says what is wrong with it.</summary>
    bool Check()
    {
        string bad = !Webhook.IsLink(link.Text.Trim()) ? "This is not a Discord webhook link. It starts with https://discord.com/api/webhooks/"
            : ping.Text.Trim() != "" && !Regex.IsMatch(ping.Text.Trim(), @"^\d{17,20}$") ? "A Discord ID has only numbers, 17 to 20 of them." : null;
        if (bad != null) { Note(bad, false); return false; }
        settings.Link = link.Text.Trim(); settings.Ping = ping.Text.Trim(); settings.Seconds = seconds.Number;
        try { settings.Save(); } catch (Exception e) { Note("Could not save: " + e.Message, false); }
        return true;
    }

    void Toggle()
    {
        if (runner != null) { runner.Stop(); runner = null; state = null; Note("Not watching.", true); }
        else
        {
            if (!Check()) return;
            looks.Clear(); seenCount = lookCount = 0; state = null;
            Runner mine = null;
            // What the last run still wants to say comes too late.
            mine = new Runner("RobloxPlayerBeta", settings.Link, settings.Ping, settings.Seconds, s => Later(() => { if (runner == mine) Show(s); }));
            runner = mine;
            Note("Looking for the game…", true);
            KeepAwake(false);
            runner.Start();
        }
        if (runner == null) Countdown(null);
        bool on = runner != null;
        start.Text = on ? "Stop" : "Start"; start.Glow = on ? Ink.Bad : Ink.Qi; link.ReadOnly = ping.ReadOnly = on; seconds.Enabled = !on;
        start.Invalidate();
    }

    void TryOut()
    {
        if (runner == null && !Check()) return;
        Note("Sending a test…", true);
        string to = settings.Link, body = Webhook.Body("🔔 Test", "Alerts from Cultivation Watcher come here.", 0x4FD8FF, settings.Ping);
        ThreadPool.QueueUserWorkItem(_ => { Shot shot = Shot.Now("RobloxPlayerBeta"); string bad = Sender.Post(to, body, shot); Later(() => Note(bad ?? (shot == null ? "Test sent, but without a picture. Open the game window to get one." : "Test sent with a picture. Look in Discord."), bad == null)); });
    }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new App());
    }
}
