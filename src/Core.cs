using System;
using System.Text.RegularExpressions;

/// <summary>What one look at the game showed.</summary>
public enum View { Gain, NoGain, Minimized, Closed }
public enum Alert { None, Stopped, Minimized, Closed, Back }

/// <summary>Decides when to send an alert. Knows nothing about windows or Discord.</summary>
public class Watch
{
    /// <summary>After the first alert, this often again, and at most this many times.</summary>
    public static readonly TimeSpan RemindEvery = TimeSpan.FromMinutes(5);
    public const int Reminders = 3;
    /// <summary>One look can misread something. Two within this time count.</summary>
    static readonly TimeSpan Together = TimeSpan.FromSeconds(10);

    readonly TimeSpan stopAfter;
    DateTime lastGain;
    DateTime? hit;
    DateTime? alerted;
    int sent;

    public Watch(DateTime start, TimeSpan stopAfter) { lastGain = start; this.stopAfter = stopAfter; }

    public DateTime LastGain { get { return lastGain; } }
    public bool Alerted { get { return alerted != null; } }

    public Alert Look(DateTime now, View view)
    {
        if (view == View.Gain)
        {
            bool sure = hit != null && now - hit.Value <= Together;
            hit = now;
            if (sure)
            {
                lastGain = now;
                bool back = alerted != null;
                alerted = null;
                sent = 0;
                return back ? Alert.Back : Alert.None;
            }
        }
        if (now - lastGain < stopAfter) return Alert.None;
        if (alerted != null && (sent > Reminders || now - alerted.Value < RemindEvery)) return Alert.None;
        // A single look with a gain is not sure yet, so wait for the next one.
        if (view == View.Gain) return Alert.None;
        alerted = now;
        sent++;
        return view == View.Closed ? Alert.Closed : view == View.Minimized ? Alert.Minimized : Alert.Stopped;
    }
}

/// <summary>When the next click is due. Roblox closes the game after 20 minutes without any.</summary>
public class AntiAfk
{
    public const int Least = 1, Most = 18, Usual = 10;
    /// <summary>Wait this long for a moment when nobody uses the mouse or the keyboard, then click anyway.</summary>
    static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);
    bool on;
    int minutes = Usual, failed;
    DateTime next;

    public bool On { get { lock (this) return on; } }
    /// <summary>When the next click comes, or null when it is off.</summary>
    public DateTime? Next { get { lock (this) return on ? next : (DateTime?)null; } }
    public bool Fails { get { lock (this) return on && failed >= 3; } }

    public void Set(DateTime now, bool on, int minutes)
    {
        lock (this)
        {
            minutes = Math.Max(Least, Math.Min(Most, minutes));
            // Nobody knows how long the game was idle before, so the first click comes after a minute.
            if (on && !this.on) { next = now.AddMinutes(1); failed = 0; }
            else if (next > now.AddMinutes(minutes)) next = now.AddMinutes(minutes);
            this.on = on; this.minutes = minutes;
        }
    }
    /// <summary>The game was used, by the user or by a click from here.</summary>
    public void Used(DateTime now) { lock (this) { next = now.AddMinutes(minutes); failed = 0; } }
    public void Failed(DateTime now) { lock (this) { next = now.AddSeconds(10); failed++; } }
    public bool Due(DateTime now, bool quiet) { lock (this) return on && now >= next && (quiet || now - next >= Patience); }
}

public static class Popups
{
    // "+34.2Sx Qi" or "+104.6Sx Physique". The reader often mistakes a letter, so the number with its short ending is enough,
    // or a short ending and the word after a number. "+25% Physique" and "2x Physique" are boosts, not gains.
    const string Ending = "(?:k|m|b|t|q[adt]?|s[xyp]|o[ct]|no|n|dc?)", Word = "(?:qi|p?hys|phy|ysiqu)";
    static readonly Regex Gain = new Regex(
        @"\+\s?\d[\d.,\s]*" + Ending + @"(?:(?![a-z])|(?=[^\w%]{0,3}" + Word + "))" +
        @"|\+\s?\d[\d.,\s]*[a-z]{2,3}[^\w%]{0,3}(?:" + Word + @"|[o0]i\b)" +
        @"|\d\s?" + Ending + @"[^\w%]{0,3}" + Word, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex Clean = new Regex(@"\+\d+(?:\.\d+)?[A-Z][a-z]?\s?(?:Qi|Physique)\b");
    static readonly Regex Lost = new Regex(@"disconnected|reconnect|error code", RegexOptions.IgnoreCase);

    public static bool IsGain(string line) { return Gain.IsMatch(line); }
    /// <summary>The gain in full, only when it was read without a mistake. Otherwise null.</summary>
    public static string Exact(string line) { Match m = Clean.Match(line); return m.Success ? m.Value : null; }
    /// <summary>Qi, Physique, or null when only the number was read.</summary>
    public static string Kind(string line)
    {
        return Regex.IsMatch(line, "ph|hys|hss|siq", RegexOptions.IgnoreCase) ? "Physique" : Regex.IsMatch(line, @"qi", RegexOptions.IgnoreCase) ? "Qi" : null;
    }
    public static bool IsDisconnected(string text) { return Lost.IsMatch(text); }
}

public static class Webhook
{
    static readonly Regex Link = new Regex(@"^https://(?:ptb\.|canary\.)?discord(?:app)?\.com/api/(?:v\d+/)?webhooks/\d+/[\w-]+$");
    public static bool IsLink(string text) { return Link.IsMatch(text); }

    static string Quote(string s) { return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\""; }

    /// <summary>`ping`: a Discord user ID, or empty for no ping.</summary>
    public static string Body(string title, string text, int color, string ping)
    {
        return "{\"username\":\"Cultivation Watcher\"," +
            (ping == "" ? "" : "\"content\":\"<@" + ping + ">\",") +
            "\"allowed_mentions\":{\"parse\":[]" + (ping == "" ? "" : ",\"users\":[\"" + ping + "\"]") + "}," +
            "\"embeds\":[{\"title\":" + Quote(title) + ",\"description\":" + Quote(text) + ",\"color\":" + color + "}]}";
    }

    /// <summary>The same message with the picture "game.jpg" in it. `foot`: a small line below, or null.</summary>
    public static string WithPicture(string body, string foot)
    {
        return body.Substring(0, body.Length - 3) + ",\"image\":{\"url\":\"attachment://game.jpg\"}" + (foot == null ? "" : ",\"footer\":{\"text\":" + Quote(foot) + "}") + "}]}";
    }
}
