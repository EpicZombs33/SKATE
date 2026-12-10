using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

/// <summary>
/// Phone notifications that bring players back without spamming them. Sets itself up, no scene work.
///
///  - Nothing is ever sent while you're playing: opening the game cancels everything that's waiting.
///  - When the game closes, a small plan is scheduled (each one replaces the last, never piles up):
///      1. Daily reward is ready     tomorrow, around the hour you usually play
///      2. Streak about to break     tomorrow evening (8 PM), only with a 3+ day streak
///      3. Unclaimed reward today    3 hours later, if you closed without claiming today's reward
///      4. Come back (3 days)        Tour level / XP to next level / AI trash talk, picked at random
///      5. Come back (7 days)        one last friendly nudge
///  - Quiet hours: nothing fires before 10 AM or after 8 PM.
///  - Permission is asked once, back on the menu after your first win (not the second the app opens).
/// Icons: "icon_0" small (white skateboard), "icon_1" large (app icon) — Project Settings > Mobile Notifications > Android.
/// </summary>
public class SkateNotifications : MonoBehaviour
{
    const string ChannelId = "skate_daily";
    const string KeyAsked  = "notify_asked";
    const int IdReward = 1, IdStreak = 2, IdComeback3 = 3, IdUnclaimed = 4, IdComeback7 = 5;
    const int QuietStart = 20, QuietEnd = 10;          // only fire between 10:00 and 20:00

    static SkateNotifications instance;
    bool ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("SkateNotifications");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SkateNotifications>();
    }

    void Start()
    {
#if UNITY_ANDROID
        if (Application.isEditor) return;
        ready = AndroidNotificationCenter.Initialize();
        if (!ready) return;
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
            ChannelId, "Daily rewards and streaks", "Daily reward, streak and come-back reminders", Importance.Default));
        ClearAll();
        SceneManager.sceneLoaded += OnSceneLoaded;
        MaybeAskPermission(SceneManager.GetActiveScene().name);
#endif
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { MaybeAskPermission(s.name); }

    // Back in the game: nothing should pop up while you're playing.
    void OnApplicationPause(bool paused)
    {
        if (!ready) return;
        if (paused) ScheduleAll();
        else ClearAll();
    }

    void OnApplicationQuit()
    {
        if (ready) ScheduleAll();
    }

    // ═════════════════ permission ═════════════════
    void MaybeAskPermission(string scene)
    {
#if UNITY_ANDROID
        if (!ready || scene != "MainMenu") return;
        if (PlayerPrefs.GetInt(KeyAsked, 0) == 1) return;
        if (PlayerProfile.Wins < 1) return;                      // after the first win, when they're having fun
        if (AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.NotRequested) return;
        PlayerPrefs.SetInt(KeyAsked, 1);
        PlayerPrefs.Save();
        new PermissionRequest();                                 // shows Android's "Allow notifications?" once
#endif
    }

    // ═════════════════ scheduling ═════════════════
    void ClearAll()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllScheduledNotifications();
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
#endif
    }

    void ScheduleAll()
    {
#if UNITY_ANDROID
        if (AndroidNotificationCenter.UserPermissionToPost != PermissionStatus.Allowed) return;
        AndroidNotificationCenter.CancelAllScheduledNotifications();

        DateTime now = DateTime.Now;
        int playHour = Mathf.Clamp(now.Hour, QuietEnd, QuietStart - 1);
        string today = now.ToString("yyyy-MM-dd");
        bool loggedToday = PlayerPrefs.GetString("daily_last_login", "") == today;
        int streak = loggedToday ? PlayerPrefs.GetInt("daily_streak", 0) : 0;
        bool claimedToday = loggedToday && PlayerPrefs.GetInt("daily_login_claimed", 0) == 1;

        // 1. tomorrow's reward
        DateTime tomorrow = now.Date.AddDays(1).AddHours(playHour).AddMinutes(UnityEngine.Random.Range(0, 30));
        if (streak >= 1)
            Send(IdReward, tomorrow, "Day " + (streak + 1) + " reward is ready",
                 Pick("Keep your " + streak + " day streak rolling. Your reward is waiting.",
                      "Day " + (streak + 1) + " of your streak is ready to claim.",
                      "Tokens are waiting. Grab them and keep the streak going."));
        else
            Send(IdReward, tomorrow, "Your daily reward is ready",
                 Pick("Free tokens and 3 new daily missions are waiting.",
                      "New day, new missions. Come grab your reward.",
                      "Your daily tokens are ready to claim."));

        // 2. streak about to break (tomorrow evening), only worth it once a streak means something
        if (streak >= 3)
            Send(IdStreak, now.Date.AddDays(1).AddHours(QuietStart - 1).AddMinutes(30),
                 "Your " + streak + " day streak ends tonight",
                 "One quick game keeps it alive. Don't let it reset to day 1!");

        // 3. closed without claiming today's reward
        if (loggedToday && !claimedToday)
        {
            DateTime later = now.AddHours(3);
            if (later.Hour >= QuietEnd && later.Hour < QuietStart && later.Date == now.Date)
                Send(IdUnclaimed, later, "You left tokens on the table",
                     "Today's login reward hasn't been claimed yet.");
        }

        // 4. come back after 3 days, with something personal
        Send(IdComeback3, now.Date.AddDays(3).AddHours(playHour), ComebackTitle(), ComebackText());

        // 5. last nudge after a week
        Send(IdComeback7, now.Date.AddDays(7).AddHours(playHour), "The board misses you",
             Pick("Your skater is waiting. Free daily reward when you're back.",
                  "Come skate a quick game. Your daily reward is waiting."));
#endif
    }

    // A come-back message about the player's own game: the next Tour level, XP to the next level,
    // or one of the AI skaters calling them out.
    static string comebackTitle, comebackText;

    static string ComebackTitle() { BuildComeback(); return comebackTitle; }
    static string ComebackText()  { return comebackText; }

    static void BuildComeback()
    {
        var options = new List<Action>();

        int next = -1;
        for (int i = 0; i < TourData.Levels.Length; i++)
            if (TourData.IsUnlocked(i) && TourData.GetStars(i) == 0) { next = i; break; }
        if (next > 0)                                            // they've started the Tour
            options.Add(() =>
            {
                comebackTitle = "Tour Level " + (next + 1) + " is waiting";
                comebackText  = TourData.Levels[next].name + " is next on the Tour. Can you get all 3 stars?";
            });

        int need = PlayerProfile.XpToNext(PlayerProfile.Level) - PlayerProfile.Xp;
        if (PlayerProfile.Level > 1 && need > 0 && need <= 150)
            options.Add(() =>
            {
                comebackTitle = "So close to Level " + (PlayerProfile.Level + 1);
                comebackText  = "Only " + need + " XP to go. One win gets you most of the way.";
            });

        options.Add(() =>
        {
            string[] names = AINames.NeutralNames;
            string who = names[UnityEngine.Random.Range(0, names.Length)];
            comebackTitle = who + " is talking trash";
            comebackText  = Pick(who + " says you've gone soft. Prove them wrong.",
                                 who + " thinks you can't land a Kickflip anymore.",
                                 who + " has been practicing. Have you?");
        });

        options[UnityEngine.Random.Range(0, options.Count)]();
    }

    static string Pick(params string[] lines) => lines[UnityEngine.Random.Range(0, lines.Length)];

    // Moves a time out of quiet hours (to 10 AM, same or next day) and sends it.
    static void Send(int id, DateTime when, string title, string text)
    {
#if UNITY_ANDROID
        if (when.Hour < QuietEnd) when = when.Date.AddHours(QuietEnd);
        else if (when.Hour >= QuietStart) when = when.Date.AddDays(1).AddHours(QuietEnd);
        if (when <= DateTime.Now.AddMinutes(5)) return;

        var n = new AndroidNotification
        {
            Title = title,
            Text = text,
            FireTime = when,
            SmallIcon = "icon_0",
            LargeIcon = "icon_1",          // the SKATE app icon, in colour, on the right side
            Style = NotificationStyle.BigTextStyle,
            Color = new Color(1f, 0.8f, 0.16f),
            ShowTimestamp = true,
        };
        AndroidNotificationCenter.SendNotificationWithExplicitID(n, ChannelId, id);
#endif
    }
}
