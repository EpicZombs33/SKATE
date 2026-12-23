using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tracks and unlocks 32 achievements. Progress is saved to PlayerPrefs
/// so it persists across sessions. Only the human player's actions count.
///
/// All achievement metadata lives in the All[] registry below — the single source
/// of truth used both for unlocking and for the browsable gallery (AchievementListUI).
///
/// SCENE SETUP:
///   Create an empty GameObject "AchievementManager" and attach this script.
///   Right-click the component in Inspector → "Reset All Achievements" to wipe saves.
/// </summary>
public class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance;

    // ── Achievement registry (single source of truth) ─────────────
    public struct AchievementDef
    {
        public readonly string id;
        public readonly string title;
        public readonly string desc;
        public AchievementDef(string id, string title, string desc)
        {
            this.id = id; this.title = title; this.desc = desc;
        }
    }

    public static readonly AchievementDef[] All =
    {
        // Wins
        new AchievementDef("first_win",          "First Win!",        "Win your first game"),
        new AchievementDef("hat_trick",          "Hat Trick",         "Win 3 games"),
        new AchievementDef("skate_legend",       "Skate Legend",      "Win 10 games"),
        new AchievementDef("hall_of_fame",       "Hall of Fame",      "Win 25 games"),
        new AchievementDef("untouchable",        "Untouchable",       "Win without getting a single letter"),
        new AchievementDef("ghost_mode",         "Ghost Mode",        "Win 5 games without getting any letters"),
        new AchievementDef("just_barely",        "Just Barely!",      "Win while sitting on S-K-A-T"),
        new AchievementDef("comeback_kid",       "Comeback Kid",      "Win after reaching S-K-A-T"),
        new AchievementDef("speed_skater",       "Speed Skater",      "Win a game in under 3 minutes"),
        new AchievementDef("last_resort",        "Last Resort",       "Win when the draw pile is completely empty"),
        new AchievementDef("never_blocked",      "Unblockable",       "Win a game without ever being blocked"),
        // Tricks
        new AchievementDef("first_trick",        "First Trick!",      "Play your first trick card"),
        new AchievementDef("jack_of_all_tricks", "Jack of All Tricks","Play all 5 trick types in one game"),
        new AchievementDef("the_impossible",     "The Impossible",    "Land an Impossible trick"),
        new AchievementDef("impossible_dream",   "Impossible Dream",  "Land 5 Impossible tricks across all games"),
        new AchievementDef("trick_master",       "Trick Master",      "Play 50 trick cards"),
        new AchievementDef("the_grind",          "The Grind",         "Play 100 trick cards"),
        new AchievementDef("copycat",            "Copycat",           "Match the active trick 3 times in one game"),
        // Obstacles
        new AchievementDef("obstacle_course",    "Obstacle Course",   "Play 3 obstacle cards in one game"),
        new AchievementDef("blocker",            "Blocker",           "Play 10 obstacle cards"),
        new AchievementDef("the_enforcer",       "The Enforcer",      "Play 5 Police cards"),
        // Recovery
        new AchievementDef("double_down",        "Double Down",       "Use 2 Recovery cards in one game"),
        new AchievementDef("recovery_pro",       "Recovery Pro",      "Use 10 recovery cards"),
        new AchievementDef("close_call",         "Close Call!",       "Recover a letter while sitting on S-K-A-T"),
        new AchievementDef("never_give_up",      "Never Give Up",     "Recover letters 3 times in a single game"),
        // Special cards
        new AchievementDef("lawbreaker",         "Lawbreaker",        "Play Break the Law to counter a Police card"),
        new AchievementDef("smooth_criminal",    "Smooth Criminal",   "Use Break the Law 3 times"),
        new AchievementDef("safety_net",         "Safety Net",        "Use a Safe Card to cancel a trick"),
        new AchievementDef("safe_keeper",        "Safe Keeper",       "Use 5 Safe Cards across all games"),
        // Misc / milestones
        new AchievementDef("skate_or_die",       "Skate or Die",      "Get all five letters and get eliminated"),
        new AchievementDef("veteran",            "Veteran",           "Play 25 games"),
        new AchievementDef("dedicated",          "Dedicated",         "Play 50 games"),
        // Power-ups
        new AchievementDef("powerup_first",      "Powered Up",        "Use your first power-up"),
        new AchievementDef("powerup_10",         "Power House",       "Use 10 power-ups total"),
        new AchievementDef("shield_save",        "Force Field",       "Block a letter with a Letter Shield"),
        // Difficulty wins
        new AchievementDef("win_hard",           "Hardened",          "Win a game on Hard difficulty"),
        new AchievementDef("win_impossible",     "The Legend",        "Win on Impossible difficulty"),
        // Shop & loot
        new AchievementDef("shop_first",         "Big Spender",       "Make your first shop purchase"),
        new AchievementDef("lootbox_first",      "Lucky Dip",         "Open your first loot box"),
        // Daily
        new AchievementDef("daily_streak_3",     "Daily Grind",       "Log in 3 days in a row"),
        new AchievementDef("daily_streak_7",     "Committed",         "Log in 7 days in a row"),
        new AchievementDef("missions_5",         "On a Mission",      "Complete 5 daily missions"),
        // Gameplay extras
        new AchievementDef("wildcard_3",         "Wild Child",        "Use a Wildcard 3 times in one game"),
        new AchievementDef("swap_3",             "The Hustler",       "Use the Swap card 3 times total"),
        // Landing chance
        new AchievementDef("locked_in",          "Locked In",         "Land 10 tricks in a row"),
        new AchievementDef("pro_skater",         "Pro Skater",        "Land 10 Pro tricks"),
        new AchievementDef("clutch",             "Clutch",            "Land a match while sitting on S-K-A-T"),
        new AchievementDef("bail_magnet",        "Bail Magnet",       "Bail 10 times"),
        new AchievementDef("gotcha",             "Gotcha",            "An opponent bails on a trick you set"),
        new AchievementDef("waxed",              "Waxed",             "Use Board Wax"),
        // 1.0.0: Ollie Run, leaderboard, new tricks
        new AchievementDef("beach_bum",          "Beach Bum",         "Clear an Ollie Run beach level"),
        new AchievementDef("snow_day",           "Snow Day",          "Clear an Ollie Run snow level"),
        new AchievementDef("world_tour",         "World Tour",        "Clear all 20 Ollie Run levels"),
        new AchievementDef("long_haul",          "Long Haul",         "Ride 500 m in Ollie Run Endless"),
        new AchievementDef("on_the_board",       "On the Board",      "Post a score to the Ollie Run leaderboard"),
        new AchievementDef("new_school",         "New School",        "Land a Varial Flip, 360 Flip, Hardflip, Boardslide and Smith Grind"),
    };

    static Dictionary<string, AchievementDef> _byId;
    static Dictionary<string, AchievementDef> ById
    {
        get
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, AchievementDef>();
                foreach (var d in All) _byId[d.id] = d;
            }
            return _byId;
        }
    }

    /// <summary>True if the given achievement id has been unlocked.</summary>
    public static bool IsUnlocked(string id) => PlayerPrefs.GetInt("ach_" + id, 0) == 1;

    /// <summary>How many achievements the player has unlocked so far.</summary>
    public static int UnlockedCount()
    {
        int n = 0;
        foreach (var d in All) if (IsUnlocked(d.id)) n++;
        return n;
    }

    // ── Persistent stat keys ──────────────────────────────────────
    const string STAT_WINS        = "ach_stat_wins";
    const string STAT_GAMES       = "ach_stat_games";
    const string STAT_TRICKS      = "ach_stat_tricks";
    const string STAT_OBSTACLES   = "ach_stat_obstacles";
    const string STAT_RECOVERIES  = "ach_stat_recoveries";
    const string STAT_IMPOSSIBLE  = "ach_stat_impossible";
    const string STAT_BREAK_LAW   = "ach_stat_break_law";
    const string STAT_SAFE_CARDS  = "ach_stat_safe_cards";
    const string STAT_POLICE      = "ach_stat_police";
    const string STAT_CLEAN_WINS  = "ach_stat_clean_wins";
    const string STAT_POWERUPS    = "ach_stat_powerups";
    const string STAT_SWAPS       = "ach_stat_swaps";
    const string STAT_LAND_STREAK = "ach_stat_land_streak";
    const string STAT_PRO_LANDS   = "ach_stat_pro_lands";
    const string STAT_BAILS       = "ach_stat_bails";

    // ── Per-game session state (reset each game) ──────────────────
    bool humanHad4Letters;
    bool humanWasBlocked;
    int  obstaclesThisGame;
    int  recoveriesThisGame;
    int  letterRecoveriesThisGame;
    int  tricksMatchedThisGame;
    int  wildcardsThisGame;
    HashSet<string> trickTypesThisGame = new HashSet<string>();
    float gameStartTime;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);     // must survive into MainMenu — the shop and loot box unlock achievements too
    }

    // DailyManager counts the login streak in its Awake, which runs before this object exists on
    // app launch, so its OnDailyLogin call was lost. Check the current streak here too.
    void Start()
    {
        if (DailyManager.Instance != null)
            OnDailyLogin(DailyManager.Instance.Streak);
    }

    /// <summary>
    /// The scene copy of this lives in Game only, so on a fresh launch the main menu had no
    /// AchievementManager at all and every menu-side unlock (loot box, shop) silently did nothing.
    /// This makes one exist from startup; the Game scene's copy then destroys itself in Awake.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("AchievementManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AchievementManager>();
    }

    // ── Lifecycle ─────────────────────────────────────────────────

    public void OnGameStart()
    {
        humanHad4Letters          = false;
        humanWasBlocked           = false;
        obstaclesThisGame         = 0;
        recoveriesThisGame        = 0;
        letterRecoveriesThisGame  = 0;
        tricksMatchedThisGame     = 0;
        wildcardsThisGame         = 0;
        trickTypesThisGame.Clear();
        gameStartTime             = Time.time;

        // Count every game started (used for Veteran)
        int games = PlayerPrefs.GetInt(STAT_GAMES, 0) + 1;
        PlayerPrefs.SetInt(STAT_GAMES, games);
        PlayerPrefs.Save();
    }

    public void OnGameEnd(Player winner)
    {
        if (winner.isAI) return;

        Player human = GameManager.Instance.players[0];

        // ── Win milestones ────────────────────────────────────────
        Unlock("first_win");

        int wins = PlayerPrefs.GetInt(STAT_WINS, 0) + 1;
        PlayerPrefs.SetInt(STAT_WINS, wins);
        PlayerPrefs.Save();

        if (wins >= 3)  Unlock("hat_trick");
        if (wins >= 10) Unlock("skate_legend");
        if (wins >= 25) Unlock("hall_of_fame");

        // ── Letter-count wins ─────────────────────────────────────
        if (human.lettersObtained.Count == 0)
        {
            Unlock("untouchable");
            int cleanWins = PlayerPrefs.GetInt(STAT_CLEAN_WINS, 0) + 1;
            PlayerPrefs.SetInt(STAT_CLEAN_WINS, cleanWins);
            if (cleanWins >= 5)
                Unlock("ghost_mode");
        }

        if (human.lettersObtained.Count == 4)
            Unlock("just_barely");

        if (humanHad4Letters)
            Unlock("comeback_kid");

        // ── Speed win ─────────────────────────────────────────────
        float elapsed = Time.time - gameStartTime;
        if (elapsed < 180f) // under 3 minutes
            Unlock("speed_skater");

        // ── Last card win ─────────────────────────────────────────
        if (GameManager.Instance.DrawPileCount == 0)
            Unlock("last_resort");

        // ── Variety win ───────────────────────────────────────────
        if (!humanWasBlocked)
            Unlock("never_blocked");

        // Difficulty wins
        if (GameSettings.Difficulty == Difficulty.Hard)
        {
            ImpossibleUnlock.AddHardWin();      // counted before the unlock so an earlier Hard win isn't double counted
            Unlock("win_hard");
        }
        if (GameSettings.Difficulty == Difficulty.Impossible)
            Unlock("win_impossible");

        // Daily mission hook
        bool hardWin  = GameSettings.Difficulty == Difficulty.Hard || GameSettings.Difficulty == Difficulty.Impossible;
        bool cleanWin = GameManager.Instance != null && GameManager.Instance.players.Count > 0 &&
                        GameManager.Instance.players[0].lettersObtained.Count == 0;
        DailyManager.Instance?.OnWin(hardWin, cleanWin);
        HolidayEvent.OnWin();
        RatePrompt.OnWin();
    }

    // ── External hooks ─────────────────────────────────────────────

    public static bool AllUnlocked() => UnlockedCount() >= All.Length;

    public void OnPowerUpUsed()
    {
        int total = PlayerPrefs.GetInt(STAT_POWERUPS, 0) + 1;
        PlayerPrefs.SetInt(STAT_POWERUPS, total);
        PlayerPrefs.Save();
        Unlock("powerup_first");
        if (total >= 10) Unlock("powerup_10");
    }

    public void OnShieldBlocked()  { Unlock("shield_save"); }
    public void OnShopPurchase()   { Unlock("shop_first"); }

    public void OnLootBoxOpened(int total)
    {
        Unlock("lootbox_first");
    }

    public void OnDailyLogin(int streak)
    {
        if (streak >= 3) Unlock("daily_streak_3");
        if (streak >= 7) Unlock("daily_streak_7");
    }

    public void OnMissionCompleted(int total)
    {
        if (total >= 5) Unlock("missions_5");
    }

    // ── Card play hook ────────────────────────────────────────────

    public void OnCardPlayed(Player player, CardData card)
    {
        if (player.isAI) return;

        switch (card.cardType)
        {
            case CardType.Trick:
                // Landing chance: a bail doesn't count as playing the trick
                var tmLand = GameManager.Instance != null ? GameManager.Instance.turnManager : null;
                if (tmLand != null && tmLand.LastTrickBailed)
                {
                    PlayerPrefs.SetInt(STAT_LAND_STREAK, 0);
                    int bails = PlayerPrefs.GetInt(STAT_BAILS, 0) + 1;
                    PlayerPrefs.SetInt(STAT_BAILS, bails);
                    PlayerPrefs.Save();
                    if (bails >= 10) Unlock("bail_magnet");
                    break;
                }
                if (tmLand != null) DailyManager.Instance?.OnTrickLanded(tmLand.LastTrickName);
                int streak = PlayerPrefs.GetInt(STAT_LAND_STREAK, 0) + 1;
                PlayerPrefs.SetInt(STAT_LAND_STREAK, streak);
                if (streak >= 10) Unlock("locked_in");
                if (tmLand != null && tmLand.LastTrickChance > 0 &&
                    LandingChance.TierOf(tmLand.LastTrickName) == LandingChance.Tier.Pro)
                {
                    int pros = PlayerPrefs.GetInt(STAT_PRO_LANDS, 0) + 1;
                    PlayerPrefs.SetInt(STAT_PRO_LANDS, pros);
                    if (pros >= 10) Unlock("pro_skater");
                }
                // New School: land each of the 5 new pro tricks once (ever)
                if (tmLand != null && DeckManager.ProTricks.Contains(tmLand.LastTrickName))
                {
                    PlayerPrefs.SetInt("ns_" + tmLand.LastTrickName, 1);
                    int got = 0;
                    foreach (string t in DeckManager.ProTricks) if (PlayerPrefs.GetInt("ns_" + t, 0) == 1) got++;
                    if (got >= DeckManager.ProTricks.Count) Unlock("new_school");
                }

                Unlock("first_trick");

                trickTypesThisGame.Add(card.cardName);
                if (trickTypesThisGame.Count >= 5)
                    Unlock("jack_of_all_tricks");

                if (card.cardName == "Wildcard")
                {
                    wildcardsThisGame++;
                    if (wildcardsThisGame >= 3) Unlock("wildcard_3");
                }

                DailyManager.Instance?.OnTrickPlayed();
                PlayerProfile.OnTrickPlayed();

                if (card.cardName == "Impossible")
                {
                    Unlock("the_impossible");

                    int imp = PlayerPrefs.GetInt(STAT_IMPOSSIBLE, 0) + 1;
                    PlayerPrefs.SetInt(STAT_IMPOSSIBLE, imp);
                    if (imp >= 5)
                        Unlock("impossible_dream");
                }

                int tricks = PlayerPrefs.GetInt(STAT_TRICKS, 0) + 1;
                PlayerPrefs.SetInt(STAT_TRICKS, tricks);
                if (tricks >= 50)  Unlock("trick_master");
                if (tricks >= 100) Unlock("the_grind");
                break;

            case CardType.Obstacle:
                DailyManager.Instance?.OnObstaclePlayed();
                obstaclesThisGame++;
                if (obstaclesThisGame >= 3)
                    Unlock("obstacle_course");

                int obs = PlayerPrefs.GetInt(STAT_OBSTACLES, 0) + 1;
                PlayerPrefs.SetInt(STAT_OBSTACLES, obs);
                if (obs >= 10)
                    Unlock("blocker");

                if (card.cardName == "Police")
                {
                    int police = PlayerPrefs.GetInt(STAT_POLICE, 0) + 1;
                    PlayerPrefs.SetInt(STAT_POLICE, police);
                    if (police >= 5)
                        Unlock("the_enforcer");
                }
                break;

            case CardType.Recovery:
                recoveriesThisGame++;
                if (recoveriesThisGame >= 2)
                    Unlock("double_down");

                int rec = PlayerPrefs.GetInt(STAT_RECOVERIES, 0) + 1;
                PlayerPrefs.SetInt(STAT_RECOVERIES, rec);
                if (rec >= 10)
                    Unlock("recovery_pro");
                break;

            case CardType.Special:
                if (card.cardName == "Break the Law")
                {
                    Unlock("lawbreaker");

                    int bl = PlayerPrefs.GetInt(STAT_BREAK_LAW, 0) + 1;
                    PlayerPrefs.SetInt(STAT_BREAK_LAW, bl);
                    if (bl >= 3)
                        Unlock("smooth_criminal");
                }
                else if (card.cardName == "Safe Card")
                {
                    Unlock("safety_net");

                    int sc = PlayerPrefs.GetInt(STAT_SAFE_CARDS, 0) + 1;
                    PlayerPrefs.SetInt(STAT_SAFE_CARDS, sc);
                    if (sc >= 5)
                        Unlock("safe_keeper");
                }
                else if (card.cardName == "Swap")
                {
                    int swaps = PlayerPrefs.GetInt(STAT_SWAPS, 0) + 1;
                    PlayerPrefs.SetInt(STAT_SWAPS, swaps);
                    if (swaps >= 3) Unlock("swap_3");
                }
                break;
        }

        PlayerPrefs.Save();
    }

    // Called from TurnManager when a trick is successfully matched
    public void OnTrickMatched(Player player)
    {
        if (player.isAI) return;

        tricksMatchedThisGame++;
        if (tricksMatchedThisGame >= 3)
            Unlock("copycat");
        if (player.lettersObtained.Count == 4)
            Unlock("clutch");
    }

    // Landing chance hooks
    public void OnOpponentBailedYourTrick() { Unlock("gotcha"); }
    public void OnWaxUsed()                 { Unlock("waxed"); }

    // ── Letter hooks ──────────────────────────────────────────────

    // Called AFTER the letter is added
    public void OnLetterGiven(Player player)
    {
        if (player.isAI) return;

        if (player.lettersObtained.Count >= 4) humanHad4Letters = true;

        if (player.isEliminated)
            Unlock("skate_or_die");
    }

    // Called BEFORE letters are removed so we see the pre-recovery count
    public void OnBeforeRecoverLetters(Player player)
    {
        if (player.isAI) return;

        if (player.lettersObtained.Count >= 4)
            Unlock("close_call");

        letterRecoveriesThisGame++;
        if (letterRecoveriesThisGame >= 3)
            Unlock("never_give_up");

        DailyManager.Instance?.OnLetterRecovered();
    }

    // Called by HandUIManager when the human was blocked this game
    public void OnHumanBlocked()
    {
        humanWasBlocked = true;
    }

    // ── Veteran milestone ─────────────────────────────────────────
    // Check here so it fires regardless of win/loss
    public void CheckVeteran()
    {
        int games = PlayerPrefs.GetInt(STAT_GAMES, 0);
        if (games >= 25)
            Unlock("veteran");
        if (games >= 50)
            Unlock("dedicated");
    }

    // ── Internal unlock ───────────────────────────────────────────

    /// <summary>Unlock from outside a match (Ollie Run, leaderboard). Same toast + reward.</summary>
    public static void Grant(string id) => Unlock(id);

    static void Unlock(string id)
    {
        string key = "ach_" + id;
        if (PlayerPrefs.GetInt(key, 0) == 1) return;

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();

        AchievementDef def;
        if (!ById.TryGetValue(id, out def)) return;   // unknown id — ignore

        Debug.Log("Achievement Unlocked: " + def.title);

        // small token reward (kept low on purpose so it never replaces buying tokens)
        int reward = RewardFor(id);
        if (reward > 0) Economy.Add(reward);

        AchievementToast.Show(def.title, def.desc, reward);
    }

    // Tokens for each achievement: easy 5, medium 10, hard 25 (about 490 total for all of them).
    static readonly HashSet<string> HardOnes = new HashSet<string> {
        "skate_legend", "hall_of_fame", "ghost_mode", "impossible_dream", "the_grind",
        "win_impossible", "dedicated", "daily_streak_7", "world_tour", "new_school" };
    static readonly HashSet<string> MediumOnes = new HashSet<string> {
        "hat_trick", "untouchable", "just_barely", "comeback_kid", "speed_skater", "last_resort",
        "never_blocked", "jack_of_all_tricks", "the_impossible", "trick_master", "copycat", "blocker",
        "the_enforcer", "recovery_pro", "close_call", "never_give_up", "smooth_criminal", "safe_keeper",
        "veteran", "powerup_10", "win_hard", "missions_5", "wildcard_3", "swap_3",
        "locked_in", "pro_skater", "clutch", "snow_day", "long_haul" };

    public static int RewardFor(string id)
    {
        if (HardOnes.Contains(id)) return 25;
        if (MediumOnes.Contains(id)) return 10;
        return 5;
    }

    // ── Debug reset ───────────────────────────────────────────────

    [ContextMenu("Reset All Achievements")]
    void ResetAll()
    {
        foreach (var d in All) PlayerPrefs.DeleteKey("ach_" + d.id);

        PlayerPrefs.DeleteKey(STAT_WINS);
        PlayerPrefs.DeleteKey(STAT_GAMES);
        PlayerPrefs.DeleteKey(STAT_TRICKS);
        PlayerPrefs.DeleteKey(STAT_OBSTACLES);
        PlayerPrefs.DeleteKey(STAT_RECOVERIES);
        PlayerPrefs.DeleteKey(STAT_IMPOSSIBLE);
        PlayerPrefs.DeleteKey(STAT_BREAK_LAW);
        PlayerPrefs.DeleteKey(STAT_SAFE_CARDS);
        PlayerPrefs.DeleteKey(STAT_POLICE);
        PlayerPrefs.DeleteKey(STAT_CLEAN_WINS);
        PlayerPrefs.DeleteKey(STAT_POWERUPS);
        PlayerPrefs.DeleteKey(STAT_SWAPS);
        PlayerPrefs.Save();
        Debug.Log("All achievements reset.");
    }
}
