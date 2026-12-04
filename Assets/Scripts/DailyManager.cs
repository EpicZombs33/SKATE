using UnityEngine;

/// <summary>
/// Handles daily login streaks and three daily missions.
/// Place one instance in the MainMenu scene — DontDestroyOnLoad keeps it alive
/// into the Game scene so it can receive in-game event hooks.
///
/// Event hooks (call from game systems):
///   DailyManager.Instance?.OnWin();
///   DailyManager.Instance?.OnTrickPlayed();
///   DailyManager.Instance?.OnObstaclePlayed();
///   DailyManager.Instance?.OnPowerUpUsed();
///   DailyManager.Instance?.OnLetterRecovered();
/// </summary>
public class DailyManager : MonoBehaviour
{
    public static DailyManager Instance;

    // ── Mission definitions ────────────────────────────────────────
    public struct MissionDef
    {
        public string id;
        public string title;
        public string desc;
        public int    goal;
        public int    reward;
    }

    static readonly MissionDef[] AllMissions =
    {
        new MissionDef { id="win_game",       title="Winner",       desc="Win a game",            goal=1, reward=60  },
        new MissionDef { id="play_tricks",    title="Trick Artist", desc="Play 5 trick cards",    goal=5, reward=35  },
        new MissionDef { id="play_obstacles", title="Blocker",      desc="Play 3 obstacle cards", goal=3, reward=40  },
        new MissionDef { id="use_powerup",    title="Power Up",     desc="Use a power-up",        goal=1, reward=30  },
        new MissionDef { id="recover",        title="Bounce Back",  desc="Recover a letter",      goal=1, reward=25  },
    };

    const string KEY_LAST_LOGIN   = "daily_last_login";
    const string KEY_STREAK       = "daily_streak";
    const string KEY_MISSIONS     = "daily_missions";
    const string KEY_LOGIN_CLAIMED = "daily_login_claimed";
    const string PRE_PROG         = "daily_prog_";
    const string PRE_CLAIMED      = "daily_claimed_";

    public int      Streak        { get; private set; }
    public int      LoginReward   { get; private set; }
    public bool     LoginClaimed  => PlayerPrefs.GetInt(KEY_LOGIN_CLAIMED, 0) == 1;
    public string[] TodayMissions { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        CheckDailyLogin();
    }

    // ── Login check ────────────────────────────────────────────────

    void CheckDailyLogin()
    {
        string today     = System.DateTime.Now.ToString("yyyy-MM-dd");
        string lastLogin = PlayerPrefs.GetString(KEY_LAST_LOGIN, "");
        Streak           = PlayerPrefs.GetInt(KEY_STREAK, 0);

        if (lastLogin != today)
        {
            // Extend or break streak
            string yesterday = System.DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            Streak = (lastLogin == yesterday) ? Streak + 1 : 1;

            PlayerPrefs.SetString(KEY_LAST_LOGIN, today);
            PlayerPrefs.SetInt(KEY_STREAK, Streak);
            PlayerPrefs.SetInt(KEY_LOGIN_CLAIMED, 0);

            LoginReward = StreakReward(Streak);

            // Regenerate today's missions and reset progress
            TodayMissions = PickMissions(today);
            PlayerPrefs.SetString(KEY_MISSIONS, string.Join(",", TodayMissions));
            foreach (string id in TodayMissions)
            {
                PlayerPrefs.SetInt(PRE_PROG    + id, 0);
                PlayerPrefs.SetInt(PRE_CLAIMED + id, 0);
            }

            PlayerPrefs.Save();
            AchievementManager.Instance?.OnDailyLogin(Streak);
        }
        else
        {
            LoginReward   = StreakReward(Streak);
            string saved  = PlayerPrefs.GetString(KEY_MISSIONS, "");
            TodayMissions = saved.Length > 0 ? saved.Split(',') : PickMissions(today);
        }
    }

    int StreakReward(int streak)
    {
        if (streak >= 7) return 50;
        if (streak >= 3) return 30;
        return 15;
    }

    string[] PickMissions(string dateStr)
    {
        int seed = dateStr.GetHashCode();
        var rng  = new System.Random(seed);
        int[] idx = { 0, 1, 2, 3, 4 };
        for (int i = 4; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int t = idx[i]; idx[i] = idx[j]; idx[j] = t;
        }
        return new[] { AllMissions[idx[0]].id, AllMissions[idx[1]].id, AllMissions[idx[2]].id };
    }

    // ── Claim login reward ─────────────────────────────────────────

    public bool ClaimLoginReward()
    {
        if (LoginClaimed || LoginReward <= 0) return false;
        Economy.Add(LoginReward);
        PlayerPrefs.SetInt(KEY_LOGIN_CLAIMED, 1);
        PlayerPrefs.Save();
        DailyUI.Instance?.Refresh();
        return true;
    }

    // ── Mission progress ───────────────────────────────────────────

    void AddProgress(string missionId, int amount = 1)
    {
        if (TodayMissions == null) return;
        if (System.Array.IndexOf(TodayMissions, missionId) < 0) return;

        MissionDef def = GetDef(missionId);
        if (def.id == null) return;

        string key = PRE_PROG + missionId;
        int before = PlayerPrefs.GetInt(key, 0);
        if (before >= def.goal) return;        // already done — don't re-save or re-announce it

        int prog = Mathf.Min(before + amount, def.goal);
        PlayerPrefs.SetInt(key, prog);
        PlayerPrefs.Save();

        DailyUI.Instance?.Refresh();

        // only the moment it tips over counts, or the banner fires on every extra trick card
        if (prog >= def.goal && PlayerPrefs.GetInt(PRE_CLAIMED + missionId, 0) == 0)
            AchievementToast.Show(def.title, "Complete — claim your reward!", 0, "MISSION READY!");
    }

    public int GetProgress(string missionId) =>
        PlayerPrefs.GetInt(PRE_PROG + missionId, 0);

    public bool IsComplete(string missionId)
    {
        MissionDef def = GetDef(missionId);
        return def.id != null && GetProgress(missionId) >= def.goal;
    }

    public bool IsClaimed(string missionId) =>
        PlayerPrefs.GetInt(PRE_CLAIMED + missionId, 0) == 1;

    public bool ClaimMission(string missionId)
    {
        if (!IsComplete(missionId) || IsClaimed(missionId)) return false;
        MissionDef def = GetDef(missionId);
        Economy.Add(def.reward);
        PlayerPrefs.SetInt(PRE_CLAIMED + missionId, 1);
        PlayerPrefs.Save();

        int total = PlayerPrefs.GetInt("stat_missions_done", 0) + 1;
        PlayerPrefs.SetInt("stat_missions_done", total);
        PlayerPrefs.Save();
        AchievementManager.Instance?.OnMissionCompleted(total);

        DailyUI.Instance?.Refresh();
        return true;
    }

    // ── Lookup helpers ─────────────────────────────────────────────

    public MissionDef GetDef(string id)
    {
        foreach (var m in AllMissions)
            if (m.id == id) return m;
        return default;
    }

    public MissionDef[] GetTodayDefs()
    {
        if (TodayMissions == null) return new MissionDef[0];
        var result = new MissionDef[TodayMissions.Length];
        for (int i = 0; i < TodayMissions.Length; i++)
            result[i] = GetDef(TodayMissions[i]);
        return result;
    }

    // ── Game event hooks ───────────────────────────────────────────

    public void OnWin()             => AddProgress("win_game");
    public void OnTrickPlayed()     => AddProgress("play_tricks");
    public void OnObstaclePlayed()  => AddProgress("play_obstacles");
    public void OnPowerUpUsed()     => AddProgress("use_powerup");
    public void OnLetterRecovered() => AddProgress("recover");
}
