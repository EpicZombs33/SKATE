using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Tour (campaign): 10 levels against the AI. Each level sets the number of
/// opponents, the difficulty and an optional twist. Win to earn 1-3 stars:
///   3 stars = took no letters during the match, 2 stars = took 1-2, 1 star = any win.
/// Beating a level unlocks the next one. Rewards are paid the FIRST time a level is
/// beaten, plus a bonus the first time you get all 3 stars on it.
/// Progress is saved in PlayerPrefs ("tour_stars_N").
/// </summary>
public static class TourData
{
    public class Level
    {
        public string name;
        public int opponents;           // 1-3 AI
        public Difficulty difficulty;
        public int startLetters;        // twist: you start the match with this many letters
        public bool noPowerUps;         // twist: power-ups can't be used
        public int tokens;              // first-clear reward
        public string powerUpId;        // first-clear reward (null = none)
        public bool lootBox;            // first-clear reward: one free loot box

        public Level(string name, int opponents, Difficulty difficulty, int tokens,
                     string powerUpId = null, bool lootBox = false,
                     int startLetters = 0, bool noPowerUps = false)
        {
            this.name = name; this.opponents = opponents; this.difficulty = difficulty;
            this.tokens = tokens; this.powerUpId = powerUpId; this.lootBox = lootBox;
            this.startLetters = startLetters; this.noPowerUps = noPowerUps;
        }
    }

    public const int ThreeStarBonus = 25;

    // Picture for each level's card (sprites in Resources/Tables), same order as Levels.
    public static readonly string[] Venues =
    {
        "table_garage", "table_street", "table_brick", "table_wood", "table_concrete",
        "table_stickers", "table_pool", "table_brick", "table_street", "table_rooftop",
    };

    public static readonly Level[] Levels =
    {
        new Level("The Driveway",      1, Difficulty.Easy,    25),
        new Level("Cul-de-sac",        1, Difficulty.Medium,  40,  "pu_peek"),
        new Level("School Yard",       2, Difficulty.Easy,    40),
        new Level("Parking Lot",       2, Difficulty.Medium,  50,  "pu_draw",   noPowerUps: true),
        new Level("Skate Park",        3, Difficulty.Medium,  60,  null,        lootBox: true),
        new Level("Downtown Plaza",    2, Difficulty.Hard,    75,  "pu_shield", startLetters: 1),
        new Level("The Ditch",         1, Difficulty.Hard,    75,  "pu_reroll"),
        new Level("Rail Yard",         3, Difficulty.Hard,    100, "pu_skip",   noPowerUps: true),
        new Level("Contest Qualifier", 3, Difficulty.Hard,    125, "pu_hand",   startLetters: 1),
        new Level("The Final (Boss)",  3, Difficulty.Hard,    200, null,        lootBox: true,
                  startLetters: 1, noPowerUps: true),
    };

    // ── Which level is being played right now (-1 = normal game, not the Tour) ──
    public static int ActiveIndex = -1;
    public static bool IsActive => ActiveIndex >= 0 && ActiveIndex < Levels.Length;
    public static Level Active => IsActive ? Levels[ActiveIndex] : null;

    /// <summary>Set when a Tour match ends, so the menu reopens the Tour screen.</summary>
    public static bool ReturnToTour;

    // ── Progress ──
    public static int GetStars(int i) => PlayerPrefs.GetInt("tour_stars_" + i, 0);
    public static bool IsUnlocked(int i) => i == 0 || GetStars(i - 1) > 0;
    public static int TotalStars()
    {
        int n = 0;
        for (int i = 0; i < Levels.Length; i++) n += GetStars(i);
        return n;
    }

    /// <summary>Short line for the level list: "2 AI · Medium · Twist: no power-ups".</summary>
    public static string Describe(Level l)
    {
        string s = l.opponents + " AI · " + l.difficulty;
        var twists = new List<string>();
        if (l.startLetters > 0) twists.Add("you start with " + "SKATE".Substring(0, l.startLetters));
        if (l.noPowerUps)       twists.Add("no power-ups");
        if (twists.Count > 0) s += " · " + string.Join(", ", twists);
        return s;
    }

    /// <summary>Reward line: "+75 tokens, Peek".</summary>
    public static string RewardText(Level l)
    {
        var parts = new List<string> { "+" + l.tokens + " " + Economy.TokenName };
        if (!string.IsNullOrEmpty(l.powerUpId)) parts.Add(PowerUpName(l.powerUpId));
        if (l.lootBox) parts.Add("free loot box");
        return string.Join(", ", parts);
    }

    static string PowerUpName(string id)
    {
        foreach (ShopItem it in ShopCatalog.All) if (it.id == id) return it.displayName;
        return id;
    }

    public struct Result
    {
        public bool won;
        public int stars;          // stars this match (0 if lost)
        public bool firstClear;
        public bool firstThreeStar;
        public int tokensPaid;
    }

    /// <summary>Called once when a Tour match ends. Saves stars and pays rewards.</summary>
    public static Result Finish(bool humanWon, int lettersTakenThisMatch)
    {
        var r = new Result();
        if (!IsActive) return r;
        ReturnToTour = true;               // going back to the menu reopens the Tour screen
        if (!humanWon) return r;

        Level l = Active;
        int i = ActiveIndex;
        r.won = true;
        r.stars = lettersTakenThisMatch <= 0 ? 3 : (lettersTakenThisMatch <= 2 ? 2 : 1);

        int before = GetStars(i);
        r.firstClear     = before == 0;
        r.firstThreeStar = r.stars == 3 && before < 3;
        if (r.stars > before)
        {
            PlayerPrefs.SetInt("tour_stars_" + i, r.stars);
            PlayerPrefs.Save();
        }

        if (r.firstClear)
        {
            r.tokensPaid += l.tokens;
            if (!string.IsNullOrEmpty(l.powerUpId)) ShopInventory.AddConsumable(l.powerUpId, 1);
            if (l.lootBox) LootBoxManager.AddFreeBox(1);
        }
        if (r.firstThreeStar) r.tokensPaid += ThreeStarBonus;
        if (r.tokensPaid > 0) Economy.Add(r.tokensPaid);
        return r;
    }
}
