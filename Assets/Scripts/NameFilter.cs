using System.Text;

/// <summary>
/// Checks a player-picked name for cuss words and slurs. Catches the usual tricks:
/// capitals, spaces or symbols between letters (f.u.c.k), number swaps (5h1t) and stretched
/// letters (fuuuck). Short words that show up inside normal names (ass in "Cassie", hell in
/// "Shelly") are only blocked when they are a whole word.
/// </summary>
public static class NameFilter
{
    public const int MaxLength = 12;

    // blocked anywhere in the name, even inside other letters
    static readonly string[] Anywhere =
    {
        "fuck", "fuk", "fck", "shit", "bitch", "biatch", "cunt", "pussy",
        "nigg", "fag", "slut", "whore", "retard", "rapist",
        "penis", "vagina", "porn", "dildo", "boob", "tits", "titty", "nazi", "hitler", "kkk",
        "wank", "twat", "bastard", "asshole", "dumbass", "jackass", "dick", "motherf",
        "chink", "kike", "tranny", "dyke", "jizz", "nude", "naked",
        "piss", "damn", "killyourself", "molest", "horny", "orgasm",
        "blowjob", "handjob", "milf", "semen", "testicle", "scrotum", "douche"
    };

    // blocked only as a whole word ("Cassie", "Shelly", "Scunthorpe" stay allowed)
    static readonly string[] WholeWord =
    {
        "ass", "hell", "hoe", "ho", "butt", "anal", "gay", "lesbo", "homo", "sexy", "suck", "sucks",
        "nut", "nuts", "balls", "turd", "poop", "pee", "stfu", "wtf", "omfg", "fu", "fy", "gtfo",
        "cock", "rape", "cum", "sex", "spic", "crap", "anus", "kys", "pedo"
    };

    /// <summary>Only letters, numbers and spaces, at most MaxLength, no double spaces.</summary>
    public static string Clean(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var sb = new StringBuilder();
        foreach (char ch in raw)
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch == ' ' && sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
        }
        string s = sb.ToString().Trim();
        if (s.Length > MaxLength) s = s.Substring(0, MaxLength).Trim();
        return s;
    }

    public static bool IsAllowed(string name)
    {
        if (string.IsNullOrEmpty(name)) return true;
        string lower = name.ToLowerInvariant();

        // whole words, after number swaps
        foreach (string w in Leet(lower).Split(' '))
            foreach (string bad in WholeWord)
                if (w == bad) return false;

        // the whole name squashed together: letters only, numbers swapped, then also with
        // stretched letters collapsed (fuuuck -> fuck)
        string squashed = LettersOnly(Leet(lower));
        string collapsed = Collapse(squashed);
        foreach (string bad in Anywhere)
            if (squashed.Contains(bad) || collapsed.Contains(bad)) return false;
        foreach (string bad in WholeWord)
            if (squashed == bad || collapsed == bad) return false;
        return true;
    }

    static string Leet(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            switch (ch)
            {
                case '0': sb.Append('o'); break;
                case '1': sb.Append('i'); break;
                case '3': sb.Append('e'); break;
                case '4': sb.Append('a'); break;
                case '5': sb.Append('s'); break;
                case '7': sb.Append('t'); break;
                case '8': sb.Append('b'); break;
                case '9': sb.Append('g'); break;
                case '@': sb.Append('a'); break;
                case '$': sb.Append('s'); break;
                default:  sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    static string LettersOnly(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s) if (ch >= 'a' && ch <= 'z') sb.Append(ch);
        return sb.ToString();
    }

    static string Collapse(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s) if (sb.Length == 0 || sb[sb.Length - 1] != ch) sb.Append(ch);
        return sb.ToString();
    }
}
