using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

[assembly: System.Reflection.AssemblyTitle("Cultivation Watcher")]
[assembly: System.Reflection.AssemblyProduct("Cultivation Watcher")]
[assembly: System.Reflection.AssemblyVersion("1.0.1.0")]

/// <summary>What the user filled in. The webhook link is saved so that only this Windows user can read it.</summary>
public class Settings
{
    public string Link = "", Ping = "";
    public int Seconds = 60, Minutes = AntiAfk.Usual;
    public bool Afk, OnTop;
    readonly string file;
    public Settings(string file)
    {
        this.file = file;
        if (!File.Exists(file)) return;
        string[] l = File.ReadAllLines(file);
        try { if (l.Length > 0 && l[0] != "") Link = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(l[0]), null, DataProtectionScope.CurrentUser)); }
        catch (Exception) { /* Saved by another Windows user, so it has to be typed again. */ }
        if (l.Length > 1) Ping = l[1].Trim();
        int s;
        if (l.Length > 2 && int.TryParse(l[2], out s)) Seconds = Math.Min(600, Math.Max(15, s));
        if (l.Length > 3) Afk = l[3] == "afk on";
        if (l.Length > 4 && int.TryParse(l[4], out s)) Minutes = Math.Min(AntiAfk.Most, Math.Max(AntiAfk.Least, s));
        if (l.Length > 5) OnTop = l[5] == "top on";
    }
    public void Save()
    {
        string link = Link == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Link), null, DataProtectionScope.CurrentUser));
        File.WriteAllLines(file, new[] { link, Ping, Seconds.ToString(), Afk ? "afk on" : "afk off", Minutes.ToString(), OnTop ? "top on" : "top off" });
    }
}

/// <summary>A picture of the game for Discord: small enough to send fast.</summary>
public class Shot
{
    public byte[] Jpeg;
    /// <summary>A line below the picture, or null.</summary>
    public string Foot;

    public static Shot Of(Bitmap game, string foot)
    {
        double fit = Math.Min(1, 1280.0 / game.Width);
        using (Bitmap b = new Bitmap(Math.Max(1, (int)(game.Width * fit)), Math.Max(1, (int)(game.Height * fit)), PixelFormat.Format24bppRgb))
        using (MemoryStream m = new MemoryStream())
        using (EncoderParameters p = new EncoderParameters(1))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(game, new Rectangle(0, 0, b.Width, b.Height));
            }
            p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L);
            b.Save(m, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), p);
            return new Shot { Jpeg = m.ToArray(), Foot = foot };
        }
    }

    /// <summary>The game right now, or null when it cannot be seen.</summary>
    public static Shot Now(string process)
    {
        try
        {
            View view;
            using (GameWindow game = new GameWindow(process)) using (Bitmap b = game.Take(out view)) return b == null ? null : Of(b, null);
        }
        catch (Exception) { return null; }
    }
}

public static class Sender
{
    /// <summary>The message and its picture in one piece, the way a web form sends a file.</summary>
    static byte[] Form(string body, Shot shot, string mark)
    {
        using (MemoryStream m = new MemoryStream())
        {
            Action<string> text = s => { byte[] d = Encoding.UTF8.GetBytes(s); m.Write(d, 0, d.Length); };
            text("--" + mark + "\r\nContent-Disposition: form-data; name=\"payload_json\"\r\nContent-Type: application/json\r\n\r\n" + Webhook.WithPicture(body, shot.Foot));
            text("\r\n--" + mark + "\r\nContent-Disposition: form-data; name=\"files[0]\"; filename=\"game.jpg\"\r\nContent-Type: image/jpeg\r\n\r\n");
            m.Write(shot.Jpeg, 0, shot.Jpeg.Length);
            text("\r\n--" + mark + "--\r\n");
            return m.ToArray();
        }
    }

    /// <summary>Null when Discord took the message, otherwise what went wrong. Never says the link. `shot`: a picture, or null.</summary>
    public static string Post(string link, string body, Shot shot)
    {
        try
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(link);
            r.Method = "POST"; r.UserAgent = "CultivationWatcher/1.0"; r.Timeout = shot == null ? 15000 : 30000;
            string mark = "watcher" + Guid.NewGuid().ToString("N");
            r.ContentType = shot == null ? "application/json" : "multipart/form-data; boundary=" + mark;
            byte[] data = shot == null ? Encoding.UTF8.GetBytes(body) : Form(body, shot, mark);
            using (Stream s = r.GetRequestStream()) s.Write(data, 0, data.Length);
            using (r.GetResponse()) return null;
        }
        catch (WebException e)
        {
            HttpWebResponse answer = e.Response as HttpWebResponse;
            if (answer == null) return "Discord cannot be reached. Check your internet.";
            int code;
            using (answer) code = (int)answer.StatusCode;
            // When Discord does not want the picture, the alert itself must still arrive.
            if (shot != null && (code == 400 || code == 403 || code == 413 || code == 415)) return Post(link, body, null);
            return code == 404 || code == 401 ? "Discord does not know this webhook link." : "Discord refused the message (" + code + ").";
        }
        // Such as a connection that is cut in the middle.
        catch (Exception) { return "The message could not be sent to Discord."; }
    }

    public static string Message(Alert alert, bool disconnected, string lastGain, DateTime lastAt, int seconds, string ping)
    {
        string last = lastGain == null ? "" : "\nLast gain: **" + lastGain + "** at " + lastAt.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture) + ".";
        switch (alert)
        {
            case Alert.Back: return Webhook.Body("✅ Cultivating Again", "Your Qi or Physique is going up again.", 0x3BA55D, "");
            case Alert.Closed: return Webhook.Body("❌ Roblox Is Closed", "You are not cultivating, because the game is not open." + last, 0xED4245, ping);
            case Alert.Minimized: return Webhook.Body("🙈 I Cannot See the Game", "Roblox is minimized, so I cannot check. Open its window again. Other windows may cover it." + last, 0xFAA61A, ping);
            default:
                return disconnected ? Webhook.Body("🔌 Roblox Disconnected", "You are not cultivating, because the game lost its connection." + last, 0xED4245, ping)
                    : Webhook.Body("⚠️ You Stopped Cultivating", "I saw no Qi or Physique gain for " + seconds + " seconds." + last, 0xED4245, ping);
        }
    }
}

/// <summary>What the window shows after each look.</summary>
public class State
{
    public string Text = "", Gain, Kind;
    /// <summary>`Seen`: this look showed a gain.</summary>
    public bool Good, Alerted, Seen;
    public View View = View.NoGain;
    public DateTime LastGain;
    public int Alerts;
    /// <summary>The next click against the idle kick, or null when that is off.</summary>
    public DateTime? NextClick;
    public bool ClickFails;
    /// <summary>The game cannot be seen at all. The window shows that at once, although the alert waits.</summary>
    public bool Hidden { get { return View == View.Minimized || View == View.Closed; } }
    public bool Alarm { get { return Alerted || Hidden; } }
}

/// <summary>Looks at the game once a second until it is stopped.</summary>
public class Runner
{
    readonly string process, link, ping;
    readonly int seconds;
    readonly Action<State> tell;
    readonly ManualResetEvent stop = new ManualResetEvent(false);
    Thread thread;
    /// <summary>Off until the window turns it on. It can change while this runs.</summary>
    public readonly AntiAfk Afk = new AntiAfk();
    /// <summary>Counts the messages, so that an old one is not tried again after a newer one.</summary>
    int newest;
    /// <summary>Why the newest message did not arrive, or null. And if it did.</summary>
    volatile string unsent;
    volatile bool arrived;

    public Runner(string process, string link, string ping, int seconds, Action<State> tell)
    { this.process = process; this.link = link; this.ping = ping; this.seconds = seconds; this.tell = tell; }

    public void Start() { thread = new Thread(Run) { IsBackground = true }; thread.Start(); }
    public void Stop() { stop.Set(); }

    void Run()
    {
        // The newest picture, and when it was taken. After the game closed, it still shows what happened last.
        Bitmap last = null;
        DateTime taken = DateTime.Now;
        try
        {
            Reader reader = new Reader();
            Watch watch = new Watch(DateTime.Now, TimeSpan.FromSeconds(seconds));
            Steady steady = new Steady();
            int alerts = 0;
            using (GameWindow game = new GameWindow(process))
                do
                {
                    View view = View.NoGain;
                    string seen = null;
                    bool lost = false;
                    string trouble = null;
                    try
                    {
                        Bitmap b = game.Take(out view);
                        if (b != null)
                        {
                            if (last != null) last.Dispose();
                            last = b; taken = DateTime.Now;
                            seen = reader.FindGain(b);
                            view = seen == null ? View.NoGain : View.Gain;
                            if (seen == null && !watch.Alerted && DateTime.Now - watch.LastGain >= TimeSpan.FromSeconds(seconds)) lost = reader.IsDisconnected(b);
                        }
                    }
                    catch (Exception e) { view = View.NoGain; game.Dispose(); trouble = "Could not look at the game: " + e.Message; }
                    if (seen != null) steady.Add(seen);
                    string lastGain = steady.Gain;
                    Alert alert = watch.Look(DateTime.Now, view);
                    if (alert != Alert.None && alert != Alert.Back) alerts++;
                    if (alert != Alert.None) Send(Sender.Message(alert, lost, lastGain, watch.LastGain, seconds, ping), last == null ? null : Picture(last, view == View.Closed || view == View.Minimized ? "The last picture I took, at " + taken.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture) : null));
                    KeepAwake();
                    int quiet = (int)(DateTime.Now - watch.LastGain).TotalSeconds;
                    string alertText = unsent != null ? unsent : watch.Alerted ? (arrived ? "Alert sent." : "Sending the alert…") : null;
                    string text = trouble != null ? trouble : view == View.Closed ? "Roblox is not open." : view == View.Minimized ? "Roblox is minimized. Open its window."
                        : seen != null || quiet < 5 && lastGain != null ? (lastGain == null ? "Cultivating." : "Cultivating: " + lastGain) : watch.Alerted ? "Not cultivating." : "No gain seen for " + quiet + " seconds.";
                    tell(new State { Text = alertText == null ? text : text + " " + alertText, Good = quiet < 5 && alertText == null && view != View.Minimized && view != View.Closed, View = view, Gain = lastGain, Kind = steady.Kind,
                        LastGain = watch.LastGain, Alerted = watch.Alerted, Alerts = alerts, Seen = seen != null, NextClick = Afk.Next, ClickFails = Afk.Fails });
                } while (!stop.WaitOne(1000));
        }
        catch (Exception e) { tell(new State { Text = "Stopped: " + e.Message, View = View.Closed }); }
        finally { if (last != null) last.Dispose(); }
    }

    void KeepAwake()
    {
        if (!Afk.On) return;
        IntPtr h = GameWindow.Find(process);
        if (!Mouse.CanSee(h)) return;
        if (Mouse.Playing(h)) Afk.Used(DateTime.Now);
        else if (Afk.Due(DateTime.Now, Mouse.Quiet())) { if (Mouse.Click(h)) Afk.Used(DateTime.Now); else Afk.Failed(DateTime.Now); }
    }

    /// <summary>An alert without a picture is better than none.</summary>
    static Shot Picture(Bitmap b, string foot) { try { return Shot.Of(b, foot); } catch (Exception) { return null; } }

    /// <summary>In the background, and again when the internet is gone for a moment.</summary>
    void Send(string body, Shot shot)
    {
        int mine = Interlocked.Increment(ref newest);
        arrived = false;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            for (int n = 0; n < 20; n++)
            {
                string bad = Sender.Post(link, body, shot);
                if (mine != newest) return;
                unsent = bad;
                arrived = bad == null;
                if (arrived || stop.WaitOne(15000) || mine != newest) return;
            }
        });
    }
}
