using UnityEngine;

/// <summary>
/// The player's profile: chosen skater, level + XP, and the stats shown on the Profile screen.
/// Everything is saved in PlayerPrefs. Wins, games and tricks reuse the counters the
/// AchievementManager already keeps, so those stats include games played before this existed.
///
/// XP per match: win 100, loss 40, +5 per trick card you play, +25 per new Tour star.
/// Each level-up pays 15 tokens; every 5th level also gives a free loot box.
/// </summary>
public static class PlayerProfile
{
    // ── tuning ──
    public const int XpWin = 100, XpLoss = 40, XpPerTrick = 5, XpPerTourStar = 25;
    public const int TokensPerLevel = 15, LootBoxEvery = 5;
    public static int XpToNext(int level) => 150 + 50 * level;     // level 1→2 needs 200, 2→3 needs 250, ...

    // ── keys ──
    const string KeySkater = "prof_skater", KeyLevel = "prof_level", KeyXp = "prof_xp";
    const string KeyLetters = "prof_letters", KeyBestStreak = "prof_best_streak";

    /// <summary>Fired when the skater, level or XP changes (the menu button listens).</summary>
    public static System.Action OnChanged;

    // ── skater ──
    public static int Skater
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeySkater, 0), 0, AINames.Avatars.Length - 1);
        set
        {
            PlayerPrefs.SetInt(KeySkater, Mathf.Clamp(value, 0, AINames.Avatars.Length - 1));
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }
    }

    public static Sprite AvatarSprite(int i)
    {
        if (i < 0 || i >= AINames.Avatars.Length) return null;
        return Resources.Load<Sprite>("Tour/avatar_" + AINames.Avatars[i]);
    }

    // ── name ──
    const string KeyName = "prof_name";
    /// <summary>The name you typed on the Profile screen, or "" if none.</summary>
    public static string Name => PlayerPrefs.GetString(KeyName, "");
    /// <summary>What shows in the game: your name, or "You" if you haven't set one.</summary>
    public static string DisplayName => string.IsNullOrEmpty(Name) ? "You" : Name;

    /// <summary>Saves a new name. False (and nothing saved) if it has a bad word in it.</summary>
    public static bool TrySetName(string raw)
    {
        string clean = NameFilter.Clean(raw);
        if (!NameFilter.IsAllowed(clean)) return false;
        PlayerPrefs.SetString(KeyName, clean);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    // ── level ──
    public static int Level => Mathf.Max(1, PlayerPrefs.GetInt(KeyLevel, 1));
    public static int Xp    => Mathf.Max(0, PlayerPrefs.GetInt(KeyXp, 0));      // progress inside the current level

    // ── stats ──
    public static int Games        => PlayerPrefs.GetInt("ach_stat_games", 0);
    public static int Wins         => PlayerPrefs.GetInt("ach_stat_wins", 0);
    public static int Losses       => Mathf.Max(0, Games - Wins);              // games you didn't win (quits count too)
    public static int WinRate      => Games > 0 ? Mathf.RoundToInt(100f * Wins / Games) : 0;
    public static int Tricks       => PlayerPrefs.GetInt("ach_stat_tricks", 0);
    public static int LettersTaken => PlayerPrefs.GetInt(KeyLetters, 0);
    public static int BestStreak
    {
        get
        {
            int best = PlayerPrefs.GetInt(KeyBestStreak, 0);
            int now  = PlayerPrefs.GetInt("daily_streak", 0);
            if (now > best) { PlayerPrefs.SetInt(KeyBestStreak, now); PlayerPrefs.Save(); best = now; }
            return best;
        }
    }

    // ── match hooks ──
    static int tricksThisMatch;

    public static void OnMatchStart() { tricksThisMatch = 0; }
    public static void OnTrickPlayed() { tricksThisMatch++; }

    public static void OnLetterTaken()
    {
        PlayerPrefs.SetInt(KeyLetters, LettersTaken + 1);
        PlayerPrefs.Save();
    }

    /// <summary>Extra XP outside a match (daily missions, Ollie Run). Pays level-ups like a match does.</summary>
    public static void AddXp(int xp, string reason)
    {
        if (xp <= 0) return;
        int level = Level, cur = Xp + xp;
        while (cur >= XpToNext(level))
        {
            cur -= XpToNext(level);
            level++;
            Economy.Add(TokensPerLevel);
            bool box = level % LootBoxEvery == 0;
            if (box) LootBoxManager.AddFreeBox(1);
            AchievementToast.Show("Level " + level,
                                  "+" + xp + " XP" + (reason != null ? " from " + reason : "") + (box ? "\nBonus: free Loot Box" : ""),
                                  TokensPerLevel, "LEVEL UP!");
        }
        PlayerPrefs.SetInt(KeyLevel, level);
        PlayerPrefs.SetInt(KeyXp, cur);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    /// <summary>What a match gave, for the XP row on the results screen.</summary>
    public struct MatchXp { public int gained, levelBefore, xpBefore, levelAfter, xpAfter; }

    /// <summary>Called once when a match ends. Gives XP, pays level-up rewards and shows the banners.</summary>
    public static MatchXp OnMatchEnd(bool won, int newTourStars)
    {
        int xp = (won ? XpWin : XpLoss) + XpPerTrick * tricksThisMatch + XpPerTourStar * Mathf.Max(0, newTourStars);
        tricksThisMatch = 0;

        var mx = new MatchXp { gained = xp, levelBefore = Level, xpBefore = Xp };
        int level = Level, cur = Xp + xp;
        while (cur >= XpToNext(level))
        {
            cur -= XpToNext(level);
            level++;
            Economy.Add(TokensPerLevel);
            bool box = level % LootBoxEvery == 0;
            if (box) LootBoxManager.AddFreeBox(1);
            AchievementToast.Show("Level " + level,
                                  "+" + xp + " XP this match" + (box ? "\nBonus: free Loot Box" : ""),
                                  TokensPerLevel, "LEVEL UP!");
        }
        PlayerPrefs.SetInt(KeyLevel, level);
        PlayerPrefs.SetInt(KeyXp, cur);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        mx.levelAfter = level;
        mx.xpAfter = cur;
        return mx;
    }
}
