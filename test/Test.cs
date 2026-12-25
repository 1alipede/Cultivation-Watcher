using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Windows.Forms;

/// <summary>A pretend game. It stays behind every other window and never takes the keyboard.</summary>
class FakeGame : Form
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
    public FakeGame(int gainFor, int quietFor, string lost)
    {
        Text = "Pretend Game"; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(100, 80, 1200, 700); BackColor = Color.DarkSlateGray; DoubleBuffered = true;
        Stopwatch t = Stopwatch.StartNew();
        int n = 0;
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (s, e) => { n++; if (t.Elapsed.TotalSeconds > gainFor * 2 + quietFor) Close(); else Invalidate(); };
        Paint += (s, e) =>
        {
            double at = t.Elapsed.TotalSeconds;
            bool on = at < gainFor || at > gainFor + quietFor;
            using (Font f = new Font("Times New Roman", 20, FontStyle.Bold))
            {
                e.Graphics.DrawString("Demon Emperor " + n % 10, f, Brushes.Red, 500, 330);
                if (on) for (int k = 0; k < 3; k++) e.Graphics.DrawString("+34.2Sx Qi", f, Brushes.PaleTurquoise, 520, 90 + 45 * k);
                else if (lost != "") e.Graphics.DrawString(lost, f, Brushes.White, 480, 400);
            }
        };
        // Says in its title which click came.
        int clicks = 0; MouseUp += (s, e) => Text = "Clicked " + e.Button + " " + ++clicks;
        Shown += (s, e) => { SetWindowPos(Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); timer.Start(); };
    }
}

/// <summary>The real window, but fully see-through, also for clicks, and it never takes the keyboard. Windows still draws it.</summary>
class Ghost : App
{
    public bool Covered, InUse;
    public int Drawn, Icons;
    public Ghost() { StartPosition = FormStartPosition.Manual; Location = Point.Empty; ShowInTaskbar = false; Opacity = 0; }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x080800A0; return p; } }
    internal override bool Active { get { return InUse; } }
    internal override bool Seen(Rectangle part) { return !Covered; }
    protected override void OnPaint(PaintEventArgs e) { Drawn++; base.OnPaint(e); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x80) Icons++; base.WndProc(ref m); }
}

/// <summary>Almost see-through, so that nobody notices it, but Windows still finds it at a point of the screen.</summary>
class Faint : App
{
    public Faint() { StartPosition = FormStartPosition.Manual; Location = Point.Empty; ShowInTaskbar = false; Opacity = .005; }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08080088; return p; } }
}

class Test
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ": got " + got + ", want " + want);
    }

    static string Play(int stopAfter, params object[] steps)
    {
        DateTime t = new DateTime(2026, 1, 1); Watch w = new Watch(t, TimeSpan.FromSeconds(stopAfter)); List<string> all = new List<string>(); int at = 0;
        for (int i = 0; i < steps.Length; i += 2)
            for (int n = 0; n < (int)steps[i]; n++, at++) { Alert a = w.Look(t.AddSeconds(at), (View)steps[i + 1]); if (a != Alert.None) all.Add(at + a.ToString()); }
        return string.Join(" ", all);
    }

    static void Eyes()
    {
        Eye e = new Eye(); int blinks = 0, left = 0, right = 0; bool shut = false;
        for (int n = 0; n < 40; n++) e.Tick(.05, EyeMood.Asleep);
        Is(e.Open, 0, "asleep, the eye is closed"); Is(e.Tick(.2, EyeMood.Asleep), false, "asleep, nothing moves");
        for (int n = 0; n < 360; n++)
        {
            e.Tick(.05, EyeMood.Watching);
            if (n > 10) { if (e.Open == 0 && !shut) blinks++; shut = e.Open == 0; if (e.Look < 0) left++; if (e.Look > 0) right++; }
        }
        Is(blinks, 6, "three blinks in nine seconds"); Is(left > 10 && right > 10, true, "looks to both sides");
        int least = 9, light = 0; for (int n = 0; n < 200; n++) { e.Tick(.05, EyeMood.Alarm); if (n > 10) least = Math.Min(least, e.Open); if (e.Bright) light++; }
        Is(least, Eye.Steps, "alarm: wide open"); Is(light > 80 && light < 120, true, "alarm: flashes");
        for (int n = 0; n < 40; n++) e.Tick(.05, EyeMood.Blind); Is(e.Open, 3, "cannot see: half open");
        IntPtr a = e.ToIcon(32); Is(a != IntPtr.Zero && a == e.ToIcon(32), true, "each icon is made once"); e.Free();
        // The slow clock, while the game is in use, must still show a blink.
        Eye slow = new Eye(); int closed = 0; for (int n = 0; n < 400; n++) { slow.Tick(slow.Busy ? .05 : .2, EyeMood.Watching); if (n > 20 && slow.Open == 0) closed++; } Is(closed > 5, true, "blinks with the slow clock");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

    const System.Reflection.BindingFlags Mine = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    static T Get<T>(App w, string name) { return (T)typeof(App).GetField(name, Mine).GetValue(w); }
    static void Set(App w, string name, object to) { typeof(App).GetField(name, Mine).SetValue(w, to); }
    static void Pump(int ms) { Stopwatch t = Stopwatch.StartNew(); while (t.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); } }
    static int Pictures(Ghost w) { Pump(300); w.Drawn = 0; Pump(700); return w.Drawn; }
    static void Smooth(int pictures, string what) { Is(pictures >= 17 && pictures <= 26, true, "smooth " + what + ", " + pictures + " pictures in 0.7 s"); }

    /// <summary>How often the window draws itself, and that it does not while nobody can see it.</summary>
    static void Drawing(State gain, State stopped)
    {
        using (Ghost w = new Ghost())
        {
            w.Show(); Is(Pictures(w), 0, "idle beside another window: draws nothing");
            w.InUse = true; Smooth(Pictures(w), "while it is in use"); w.InUse = false;
            w.Preview(gain); int beside = Pictures(w); Smooth(beside, "beside another window");

            // As fast as the time goes, also when Windows is late.
            double from = Get<double>(w, "turn"); while (Get<double>(w, "turn") == from) Application.DoEvents();
            from = Get<double>(w, "turn"); Set(w, "flash", 1.0); Stopwatch t = Stopwatch.StartNew(); Pump(100); double fade = Get<double>(w, "flash") / Math.Pow(.88, t.Elapsed.TotalSeconds / .05);
            Thread.Sleep(400); Pump(300); double moved = (Get<double>(w, "turn") - from) / t.Elapsed.TotalSeconds;
            Is(moved > .9 && moved < 1.1, true, "moves as fast as the time goes, " + moved.ToString("0.00")); Is(fade > .8 && fade < 1.25, true, "a flash fades as fast as before, " + fade.ToString("0.00"));

            // Covered or minimized: no picture of the window, but the eye on the taskbar goes on.
            w.Covered = true; Is(Pictures(w), 0, "covered: draws nothing"); Blinks(w, "covered");
            w.Covered = false; Smooth(Pictures(w), "when it is seen again");
            ShowWindow(w.Handle, 7); Is(w.WindowState, FormWindowState.Minimized, "is minimized"); int asked = 0; w.Invalidated += (s, e) => asked++;
            Is(Pictures(w) + asked, 0, "minimized: draws nothing"); Blinks(w, "minimized");
            w.Preview(stopped); w.Icons = 0; Pump(1300); Is(w.Icons >= 4, true, "minimized: the eye on the taskbar flashes, " + w.Icons / 2 + " times");
            ShowWindow(w.Handle, 4); Smooth(Pictures(w), "after it was minimized");

            double best = 99, all = 0; w.Preview(gain); Application.DoEvents();
            for (int n = 0; n < 60; n++) { t = Stopwatch.StartNew(); typeof(App).GetMethod("Tick", Mine).Invoke(w, null); w.Update(); best = Math.Min(best, t.Elapsed.TotalMilliseconds); all += t.Elapsed.TotalMilliseconds; }
            // The quickest one counts, because other programs slow the rest down.
            Console.WriteLine("beside another window: " + beside + " pictures in 0.7 s. One picture of " + w.Width + " x " + w.Height + ": " + (all / 60).ToString("0.0") + " ms, the quickest " + best.ToString("0.0") + " ms"); Is(best < 4, true, "a picture is quick to draw");
        }
        // The real question to Windows, with one window over the other. Only for a moment, because a click there would be lost.
        using (Faint under = new Faint()) using (Faint over = new Faint())
        {
            Rectangle part = new Rectangle(20, 60, under.Width - 40, 200);
            under.Show(); bool free = under.Seen(part);
            over.Show(); SetWindowPos(under.Handle, over.Handle, 0, 0, 0, 0, 0x13); bool covered = under.Seen(part);
            over.Left = under.Width / 2; bool half = under.Seen(part); over.Hide(); under.Hide();
            Is(free + " " + covered + " " + half, "True False True", "knows when another window covers it, wholly or in part");
        }
    }
    static void Blinks(Ghost w, string how)
    {
        Eye eye = Get<Eye>(w, "eye"); typeof(Eye).GetField("time", Mine).SetValue(eye, 2.1); w.Icons = 0; bool shut = false;
        for (int n = 0; n < 100; n++) { Pump(10); if (eye.Open == 0) shut = true; }
        Is(shut && w.Icons >= 4, true, how + ": the eye on the taskbar blinks");
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);

    static void Afk()
    {
        DateTime t = new DateTime(2026, 1, 1); AntiAfk a = new AntiAfk();
        Is(a.Due(t.AddHours(1), true), false, "off: never"); Is(a.Next, null, "off: no next click");
        a.Set(t, true, 10);
        Is(a.Due(t.AddSeconds(59), true), false, "not at once"); Is(a.Due(t.AddSeconds(60), true), true, "first after a minute");
        a.Used(t.AddSeconds(60)); Is(a.Due(t.AddSeconds(659), true), false, "not before ten minutes"); Is(a.Due(t.AddSeconds(660), true), true, "after ten minutes");
        Is(a.Due(t.AddSeconds(661), false), false, "waits while the user types"); Is(a.Due(t.AddSeconds(720), false), true, "but not longer than a minute");
        a.Used(t.AddSeconds(660)); a.Set(t.AddSeconds(660), true, 3); Is(a.Due(t.AddSeconds(840), true), true, "shorter works at once");
        a.Used(t); a.Set(t, true, 15); a.Used(t); Is(a.Next, t.AddMinutes(15), "longer after the next click");
        a.Set(t, true, 99); a.Used(t); Is(a.Next, t.AddMinutes(18), "never longer than Roblox allows");
        for (int n = 0; n < 3; n++) a.Failed(t); Is(a.Fails && a.Next == t.AddSeconds(10), true, "tries again soon"); a.Used(t); Is(a.Fails, false, "good again");
        a.Set(t, false, 10); Is(a.Due(t.AddHours(1), true), false, "off again");
        string file = Path.GetTempFileName();
        File.WriteAllLines(file, new[] { "", "123", "90" }); Settings s = new Settings(file); Is(s.Ping + s.Seconds + s.Afk + s.Minutes + s.OnTop, "12390False10False", "settings from before");
        s.Afk = true; s.Minutes = 15; s.OnTop = true; s.Save(); s = new Settings(file); Is(s.Ping + s.Seconds + s.Afk + s.Minutes + s.OnTop, "12390True15True", "settings saved"); File.Delete(file);
        Is(Mouse.Click(IntPtr.Zero), false, "no game, no click");
    }

    /// <summary>One real click into the pretend game. Takes the mouse for half a second.</summary>
    static void RealClick()
    {
        using (Process game = Process.Start(new ProcessStartInfo(Copy(), "game 5 0 \"\"") { UseShellExecute = false, CreateNoWindow = true }))
        {
            Thread.Sleep(2000);
            IntPtr h = GameWindow.Find(Game), front = GetForegroundWindow(); Point mouse = Cursor.Position;
            Stopwatch t = Stopwatch.StartNew(); bool done = Mouse.Click(h); long took = t.ElapsedMilliseconds;
            Point after = Cursor.Position; Thread.Sleep(300); game.Refresh();
            Console.WriteLine("click took " + took + " ms, mouse " + mouse + " then " + after);
            Is(done, true, "clicked"); Is(game.MainWindowTitle, "Clicked Right 1", "one right-click arrived"); Is(front != h && GetForegroundWindow() == front, true, "the old window is in front again");
            game.WaitForExit();
        }
    }

    static void Rules()
    {
        Eyes(); Afk();
        Is(Play(30, 600, View.Gain), "", "no alert while cultivating");
        Is(Play(30, 60, View.Gain, 29, View.NoGain, 60, View.Gain), "", "a short break is fine");
        Is(Play(30, 60, View.Gain, 60, View.NoGain, 10, View.Gain), "89Stopped 121Back", "stop and back");
        Is(Play(30, 60, View.Gain, 40, View.Closed), "89Closed", "game closed");
        Is(Play(30, 60, View.Gain, 40, View.Minimized), "89Minimized", "minimized");
        Is(Play(30, 60, View.NoGain), "30Stopped", "never started");
        Is(Play(30, 60, View.Gain, 3600, View.NoGain), "89Stopped 389Stopped 689Stopped 989Stopped", "three reminders, then quiet");
        Is(Play(30, 60, View.Gain, 60, View.NoGain, 1, View.Gain, 30, View.NoGain), "89Stopped", "one misread look does not count as back");
        Is(Play(30, 60, View.Gain, 20, View.NoGain, 1, View.Gain, 20, View.NoGain), "89Stopped", "one misread look does not hold the alert back");

        foreach (string s in new[] { "+34.2Sx Qi", "+3A.2Sx Qi", "+34.2SX\u2022Qiv", "+34 2Sx-Qiv", "+34.2SXlOi", "+44.4SXAQi", "-i 2Sx.Qi", "+120K Physique", "+104.6Sx \u2022Physique", "+ 10416Sx 'Physique", "+125 5SX Rhysique", "+1.5Oc Physique", "+22.6Sx" }) Is(Popups.IsGain(s), true, s);
        foreach (string s in new[] { "Drops +", "True Immortal 100%", "Returns in 15:25", "Summon now 149", "+1 Jade", "+2 Spirit Stone", "+1 Token", "+3 Demon Core", "Loose Immortal", "Project Soul", "231.3Oc/231.3Oc", "+1 Beast Core", "+25% Physique", "2x Physique", "a ay: x2 Physique", "Server 2x Physique", "1.5x Physique gain for everyone in this", "9.1 x Physique gain", "+25% Qi, +50% Physique, +15% Drop Luck", "+251, Qi. +50%, Physique. +1 l)rop IIICk..", "Physique x250M", "Qi Gain 100K", "" }) Is(Popups.IsGain(s), false, s);
        Is(Popups.Kind("+138SX Phvsiquc") + Popups.Kind("+34.2SX�Qiv") + Popups.Kind("+188Sx") + Popups.Kind("+ 135SX l'hssi("), "PhysiqueQiPhysique", "kind");
        foreach (string[] p in new[] {
            new[] { "6) +34.2Sx Qi t", "+34.2Sx Qi" }, new[] { "+5.5TQi", "+5.5T Qi" }, new[] { "S +5.5T Qi", "+5.5T Qi" }, new[] { "+1.48SX Phvsiquc.", "+1.48Sx Physique" }, new[] { "+ 138Sx Physique", "+138Sx Physique" },
            new[] { "+91.9SX Phy*que", "+91.9Sx Physique" }, new[] { "+551 9SX Physiqtr", "+551.9Sx Physique" }, new[] { "+92SxPhysique", "+92Sx Physique" }, new[] { "+92SX 'Physique", "+92Sx Physique" }, new[] { "+3A.2Sx Qi", null }, new[] { "+ 10416Sx 'Physique", null }, new[] { "+188,Sx", null } })
            Is(Popups.Exact(p[0], null), p[1], "exact: " + p[0]);
        Is(Popups.Exact("+188,Sx", "Physique"), "+188Sx Physique", "only the number, but it is known what");
        Steady steady = new Steady(); Is(steady.Gain, null, "nothing yet");
        steady.Add("+9ZSx Physiqtr"); Is(steady.Gain + steady.Kind, "Physique", "seen, but no clear number");
        foreach (string l in new[] { "+5.5TQi", "+5.5TQi", "+5.5To", "+53TQi" }) steady.Add(l);
        Is(steady.Gain, "+5.5T Qi", "one wrong digit does not show"); foreach (string l in new[] { "+6TQi", "+6TQi", "+6TQi" }) steady.Add(l); Is(steady.Gain, "+6T Qi", "a new gain shows soon");
        steady.Add("+92SX Physique"); Is(steady.Gain, "+92Sx Physique", "from Qi to Physique");
        Is(Webhook.IsLink("https://discord.com/api/webhooks/123/ab_c-D"), true, "link"); Is(Webhook.IsLink("https://discord.com.evil.test/api/webhooks/123/abc"), false, "other site");
        Is(Webhook.IsLink("https://discord.com/channels/1/2"), false, "channel link");
        Is(Webhook.Body("a", "b", 1, ""), "{\"username\":\"Cultivation Watcher\",\"allowed_mentions\":{\"parse\":[]},\"embeds\":[{\"title\":\"a\",\"description\":\"b\",\"color\":1}]}", "body");
        Is(Webhook.WithPicture(Webhook.Body("a", "b", 1, ""), "c"), "{\"username\":\"Cultivation Watcher\",\"allowed_mentions\":{\"parse\":[]},\"embeds\":[{\"title\":\"a\",\"description\":\"b\",\"color\":1,\"image\":{\"url\":\"attachment://game.jpg\"},\"footer\":{\"text\":\"c\"}}]}", "body with a picture");
        using (Bitmap wide = new Bitmap(1920, 1040)) using (Bitmap b = new Bitmap(new MemoryStream(Shot.Of(wide, null).Jpeg))) Is(b.Size, new Size(1280, 693), "the picture is made smaller");
        using (Bitmap small = new Bitmap(800, 600)) using (Bitmap b = new Bitmap(new MemoryStream(Shot.Of(small, null).Jpeg))) Is(b.Size, new Size(800, 600), "a small one stays");
        Is(Shot.Now("NoSuchGame"), null, "no game, no picture");

        string file = Path.GetTempFileName();
        Settings a = new Settings(file) { Link = "https://discord.com/api/webhooks/1/SECRET", Ping = "1", Seconds = 45 }; a.Save();
        Settings c = new Settings(file); Is(c.Link + c.Ping + c.Seconds, a.Link + "145", "settings"); Is(File.ReadAllText(file).Contains("SECRET"), false, "link is not readable in the file"); File.Delete(file);
    }

    /// <summary>`want`: every picture in the folder shows a gain, or none does.</summary>
    static void Pictures(string folder, bool want)
    {
        Reader r = new Reader();
        string[] files = Directory.GetFiles(folder, "*.png");
        List<string> wrong = new List<string>();
        Stopwatch t = Stopwatch.StartNew();
        foreach (string f in files) using (Bitmap b = new Bitmap(f)) { string s = r.FindGain(b); if (s != null != want) wrong.Add(Path.GetFileName(f) + " " + s); }
        Console.WriteLine(Path.GetFileName(folder) + ": " + (files.Length - wrong.Count) + " of " + files.Length + " right, " + t.ElapsedMilliseconds / files.Length + " ms each. Wrong: " + string.Join(", ", wrong));
        Is(wrong.Count <= (want ? files.Length / (folder.EndsWith("far") ? 2 : 10) : 0), true, folder);
    }

    static readonly string Game = "PretendGame" + Process.GetCurrentProcess().Id;
    static string Copy()
    {
        string me = typeof(Test).Assembly.Location, to = Path.Combine(Path.GetDirectoryName(me), Game + ".exe");
        File.Copy(me, to, true);
        return to;
    }

    /// <summary>`answer`: what the pretend Discord says to a message, as a status number. Gives the messages it took.</summary>
    /// <summary>All that came to the pretend Discord, byte by byte.</summary>
    static readonly List<byte[]> Got = new List<byte[]>();
    /// <summary>The picture in a message, or null.</summary>
    static Bitmap PictureIn(byte[] all)
    {
        string s = Encoding.GetEncoding(28591).GetString(all); int at = s.IndexOf("filename=\"game.jpg\""); if (at < 0) return null;
        at = s.IndexOf("\r\n\r\n", at) + 4; int end = s.LastIndexOf("\r\n--");
        return new Bitmap(new MemoryStream(all, at, end - at));
    }
    static string Whole(string lost, int gain, int quiet, int seconds, Func<string, int> answer, List<string> shown)
    {
        int port = 40000 + Process.GetCurrentProcess().Id % 9000;
        HttpListener web = new HttpListener(); web.Prefixes.Add("http://localhost:" + port + "/"); web.Start();
        List<string> got = new List<string>();
        ThreadPool.QueueUserWorkItem(_ => { try { while (true) { var c = web.GetContext(); using (var m = new MemoryStream()) { c.Request.InputStream.CopyTo(m); byte[] all = m.ToArray(); string b = Encoding.UTF8.GetString(all); lock (Got) Got.Add(all); int code = answer(b); c.Response.StatusCode = code; if (code == 204) lock (got) got.Add(b); } c.Response.Close(); } } catch (Exception) { } });
        using (Process game = Process.Start(new ProcessStartInfo(Copy(), "game " + gain + " " + quiet + " \"" + lost + "\"") { UseShellExecute = false, CreateNoWindow = true }))
        {
            Thread.Sleep(1500);
            Runner r = new Runner(Game, "http://localhost:" + port + "/", "42", seconds, t => { lock (shown) shown.Add(t.Text); });
            r.Start(); game.WaitForExit(); Thread.Sleep((seconds + 4) * 1000); r.Stop();
        }
        web.Stop();
        lock (got) return string.Join(" | ", got.Select(b => (b.Contains("<@42>") ? "ping " : "quiet ") + System.Text.RegularExpressions.Regex.Match(b, "\"title\":\"([^\"]*)\"").Groups[1].Value));
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "game") { Application.Run(new FakeGame(int.Parse(a[1]), int.Parse(a[2]), a[3])); return 0; }
        if (a.Length > 1 && a[0] == "window")
        {
            // Pictures of the window in every state, without showing it.
            Application.EnableVisualStyles();
            // Counted here. Otherwise Windows shows a message and waits for a click.
            var errors = new List<string>(); Application.ThreadException += (s, e) => errors.Add(e.Exception.ToString());
            Action<int> pump = n => { for (; n > 0; n--) { Application.DoEvents(); Thread.Sleep(50); } };
            using (App gone = new App()) { IntPtr h = gone.Handle; }
            pump(20); Is(string.Join("\n", errors), "", "nothing ticks after the window is gone"); errors.Clear();
            // The cross of the window, pressed with real messages, while the clock runs and Start is on.
            foreach (bool on in new[] { false, true })
            {
                App w = new Ghost(); w.Show(); pump(6);
                var own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                if (on) { ((TextBox)typeof(App).GetField("link", own).GetValue(w)).Text = "https://discord.com/api/webhooks/123456789012345678/" + new string('a', 68); ((TextBox)typeof(App).GetField("ping", own).GetValue(w)).Text = ""; typeof(App).GetMethod("Toggle", own).Invoke(w, null); pump(30); }
                float k = (float)typeof(App).GetField("k", own).GetValue(w); IntPtr at = (IntPtr)(((int)(22 * k) << 16) | (int)(413 * k));
                SendMessage(w.Handle, 0x200, IntPtr.Zero, at); SendMessage(w.Handle, 0x201, (IntPtr)1, at); SendMessage(w.Handle, 0x202, IntPtr.Zero, at);
                pump(30); Is(w.IsDisposed + string.Join("\n", errors), "True", on ? "closes while it watches" : "closes"); errors.Clear();
            }
            File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
            DateTime now = DateTime.Now;
            var states = new Dictionary<string, State> {
                { "idle", null },
                { "qi", new State { Text = "Cultivating.", Good = true, Seen = true, View = View.Gain, Gain = "+34.2Sx Qi", Kind = "Qi", LastGain = now, NextClick = now.AddSeconds(280) } },
                { "physique", new State { Text = "Cultivating.", Good = true, Seen = true, View = View.Gain, Gain = "+137.8Sx Physique", Kind = "Physique", LastGain = now.AddSeconds(-14) } },
                { "unclear", new State { Text = "Cultivating.", Good = true, Seen = true, View = View.Gain, Kind = "Physique", LastGain = now } },
                { "stopped", new State { Text = "Not cultivating. Discord does not know this webhook link.", View = View.NoGain, Gain = "+137.8Sx Physique", Kind = "Physique", LastGain = now.AddSeconds(-75), Alerted = true, Alerts = 1 } },
                { "hidden", new State { Text = "Roblox is minimized. Open its window.", View = View.Minimized, Gain = "+34.2Sx Qi", Kind = "Qi", LastGain = now.AddSeconds(-3) } },
                { "minimized", new State { Text = "Roblox is minimized. Open its window. Alert sent.", View = View.Minimized, Gain = "+34.2Sx Qi", Kind = "Qi", LastGain = now.AddSeconds(-90), Alerted = true, Alerts = 2 } } };
            // The buttons, with a link that does not exist. Nothing is sent, because it stops long before the first alert.
            using (App w = new App())
            {
                IntPtr made = w.Handle; const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Func<string, object> get = n => typeof(App).GetField(n, Own).GetValue(w);
                Action press = () => typeof(App).GetMethod("Toggle", Own).Invoke(w, null);
                Action pin = () => typeof(App).GetMethod("OnMouseUp", Own).Invoke(w, new object[] { new MouseEventArgs(MouseButtons.Left, 1, (int)(337 * (float)get("k")), (int)(22 * (float)get("k")), 0) });
                pin(); using (App next = new App()) Is(w.TopMost && next.TopMost, true, "the pin keeps it on top, next time too");
                using (Bitmap b = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(a[1], "pinned.png")); }
                pin(); Is(w.TopMost, false, "the pin lets go again");
                press();
                Is(get("runner") == null && ((string)get("note")).StartsWith("This is not a Discord"), true, "no start without a link");
                ((TextBox)get("link")).Text = "https://discord.com/api/webhooks/123456789012345678/" + new string('a', 68); ((TextBox)get("ping")).Text = "12";
                press(); Is(((string)get("note")).StartsWith("A Discord ID"), true, "no start with a wrong ID");
                ((TextBox)get("ping")).Text = "";
                IntPtr sleeping = SendMessage(made, 0x7F, (IntPtr)1, IntPtr.Zero);
                press(); Is(get("runner") != null && ((TextBox)get("link")).ReadOnly, true, "started");
                for (int n = 0; n < 60 || n < 240 && (int)get("lookCount") == 0; n++) { Application.DoEvents(); Thread.Sleep(50); }
                Is((int)get("lookCount") > 0, true, "the window shows the looks"); Console.WriteLine("real look: " + get("note"));
                Is(SendMessage(made, 0x7F, (IntPtr)1, IntPtr.Zero) != sleeping, true, "the taskbar eye wakes up");
                press(); int before = (int)get("lookCount");
                for (int n = 0; n < 30; n++) { Application.DoEvents(); Thread.Sleep(50); }
                Is(get("runner") == null && get("state") == null && (int)get("lookCount") == before, true, "stopped, and nothing comes later");
                Is(new Settings(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt")).Link.EndsWith("aaa"), true, "the link is saved");
                File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
                // A gain was just seen, so no alert is out yet. The eye must not look as if it could see.
                Func<View, bool, string> look = (v, alerted) => { w.Preview(new State { Text = "", View = v, Gain = "+34.2Sx Qi", Kind = "Qi", LastGain = DateTime.Now, Alerted = alerted }); typeof(App).GetMethod("Tick", Own).Invoke(w, null); return ((Eye)get("eye")).Mood.ToString(); };
                Is(look(View.Minimized, false), "Blind", "minimized: blind at once"); Is(look(View.Closed, false), "Alarm", "closed: alarm at once");
                Is(look(View.NoGain, false), "Watching", "no gain yet: still watching"); Is(look(View.NoGain, true), "Alarm", "stopped: alarm"); Is(look(View.Gain, false), "Watching", "gains: watching");
                w.Preview(states["physique"]);
                using (Bitmap b = new Bitmap(w.Width, w.Height))
                {
                    w.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
                    Stopwatch t = Stopwatch.StartNew(); for (int n = 0; n < 40; n++) w.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
                    Console.WriteLine("one drawing: " + t.ElapsedMilliseconds / 40.0 + " ms");
                }
            }
            Drawing(states["qi"], states["stopped"]);
            using (Bitmap b = new Bitmap(1180, 330)) using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(32, 34, 40)); int x = 10;
                Action<Eye> put = e => { e.Draw(g, new RectangleF(x, 10, 180, 180)); int at = x; foreach (int s in new[] { 48, 32, 24, 16 }) { using (Icon i = Icon.FromHandle(e.ToIcon(s))) g.DrawIcon(i, at, 220); at += s + 10; } x += 195; };
                Func<EyeMood, double, Eye> eye = (m, t) => { Eye e = new Eye(); for (double n = 0; n < t; n += .05) e.Tick(.05, m); return e; };
                put(eye(EyeMood.Asleep, 1)); put(eye(EyeMood.Watching, 1.5)); put(eye(EyeMood.Watching, 4.5)); put(eye(EyeMood.Watching, .08)); put(eye(EyeMood.Alarm, 1.2)); put(eye(EyeMood.Blind, 1));
                b.Save(Path.Combine(a[1], "eyes.png"));
            }
            Is(string.Join("\n", errors), "", "no error on the way");
            foreach (var one in states)
                using (App w = new App()) using (Bitmap b = new Bitmap(w.Width, w.Height))
                {
                    if (one.Value != null && one.Value.NextClick != null) ((CheckBox)typeof(App).GetField("afk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(w)).Checked = true;
                    if (one.Value != null) w.Preview(one.Value);
                    w.CreateControl(); IntPtr h = w.Handle; foreach (Control c in w.Controls) h = c.Handle;
                    w.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(a[1], one.Key + ".png"));
                }
            Console.WriteLine(good + " good, " + bad + " bad");
            return bad;
        }
        if (a.Length == 0) Rules();
        else if (a[0] == "click") RealClick();
        else if (a[0] == "refused")
        {
            List<string> shown = new List<string>();
            Whole("", 4, 12, 5, b => 404, shown);
            Is(shown.Any(t => t.Contains("Alert sent")), false, "does not claim an alert that Discord refused");
            Is(shown.Count(t => t.Contains("does not know this webhook")) > 8, true, "the reason stays on the screen");
        }
        else if (a[0] == "late")
        {
            // Discord is away until the gains are back. The old alert must not come after that.
            int tries = 0;
            string took = Whole("", 8, 13, 5, b => { if (b.Contains("Again") || b.Contains("Closed")) return 204; tries++; return 500; }, new List<string>());
            Console.WriteLine("late run: " + string.Join(" | ", Got.Select(g => System.Text.RegularExpressions.Regex.Match(Encoding.UTF8.GetString(g), "\"title\":\"([^\"]*)\"").Groups[1].Value)));
            Is(took, "quiet ✅ Cultivating Again | ping ❌ Roblox Is Closed", "no old alert afterwards");
            Is(tries, 1, "an old alert is not tried again");
        }
        else if (a[0] == "broken")
        {
            var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); tcp.Start();
            ThreadPool.QueueUserWorkItem(_ => { try { while (true) tcp.AcceptTcpClient().Close(); } catch (Exception) { } });
            Is(Sender.Post("http://localhost:" + ((IPEndPoint)tcp.LocalEndpoint).Port + "/", new string('x', 5000000), null) != null, true, "a cut connection is no crash");
            Is(Sender.Post("not a link", "x", null) != null, true, "a bad link is no crash");
            tcp.Stop();
            // Discord does not take the picture: the message comes again without it.
            int port = 50000 + Process.GetCurrentProcess().Id % 9000; List<string> types = new List<string>();
            HttpListener web = new HttpListener(); web.Prefixes.Add("http://localhost:" + port + "/"); web.Start();
            ThreadPool.QueueUserWorkItem(_ => { try { while (true) { var c = web.GetContext(); c.Request.InputStream.CopyTo(Stream.Null); types.Add(c.Request.ContentType.Split(';')[0]); c.Response.StatusCode = types.Count == 1 ? 413 : 204; c.Response.Close(); } } catch (Exception) { } });
            using (Bitmap b = new Bitmap(300, 200)) Is(Sender.Post("http://localhost:" + port + "/", Webhook.Body("a", "b", 1, ""), Shot.Of(b, null)), null, "arrives without the picture");
            Is(string.Join(" ", types), "multipart/form-data application/json", "first with, then without"); web.Stop();
            // A graphics card that was reset: after an error, everything is made anew.
            GameWindow g = new GameWindow("Test"); var field = typeof(GameWindow).GetField("device", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(g, typeof(GameWindow).GetMethod("MakeDevice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null));
            g.Dispose(); Is(field.GetValue(g), null, "a lost graphics device is not kept");
        }
        else if (a[0] != "whole") Pictures(a[0], !Path.GetFileName(a[0]).StartsWith("neg"));
        else
        {
        string whole = Whole("Disconnected", 5, 12, 5, b => 204, new List<string>());
        Console.WriteLine("whole run: " + whole);
        Is(whole, "ping 🔌 Roblox Disconnected | quiet ✅ Cultivating Again | ping ❌ Roblox Is Closed", "whole run behind other windows");
        List<Bitmap> shots = Got.Select(PictureIn).ToList();
        Is(shots.Count == 3 && shots.All(b => b != null && b.Width > 1000 && b.GetPixel(200, 600).G > 60), true, "each alert has a picture of the game");
        Is(string.Join(" ", Got.Select(g => Encoding.UTF8.GetString(g).Contains("The last picture I took"))), "False False True", "says when the picture is older");
        if (a.Length > 1) for (int n = 0; n < shots.Count; n++) shots[n].Save(Path.Combine(a[1], "alert" + n + ".png"));
        }
        Console.WriteLine(good + " good, " + bad + " bad");
        return bad == 0 ? 0 : 1;
    }
}
