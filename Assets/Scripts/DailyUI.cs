using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Daily panel UI — login streak, daily reward, and 3 daily missions.
/// Built by Tools > Add Daily Panel.
/// </summary>
public class DailyUI : MonoBehaviour
{
    public static DailyUI Instance;

    [Header("Panel")]
    public GameObject panel;

    [Header("Login section")]
    public TMP_Text streakLabel;
    public TMP_Text loginRewardLabel;
    public Button   claimLoginButton;

    [Header("Mission rows (3 rows, each: title, desc, progress, claim button)")]
    public TMP_Text[]  missionTitles   = new TMP_Text[3];
    public TMP_Text[]  missionDescs    = new TMP_Text[3];
    public TMP_Text[]  missionProgress = new TMP_Text[3];
    public Button[]    missionClaim    = new Button[3];
    public TMP_Text[]  missionStatus   = new TMP_Text[3];   // "CLAIM" / "DONE" / ""

    [Header("Pixel Style (optional — set by Tools > Restyle Daily)")]
    public Image[] streakDays;                 // 7 day boxes
    public Image[] missionBars;                // 3 progress fills (Image Type = Filled)
    public Color dayDoneColor   = new Color(0.18f, 0.62f, 0.28f);
    public Color dayTodayColor  = new Color(0.95f, 0.45f, 0.10f);
    public Color dayFutureColor = new Color(0.17f, 0.19f, 0.25f);

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Refresh()
    {
        DailyManager dm = DailyManager.Instance;
        if (dm == null) return;

        // Streak + login reward
        if (streakLabel      != null) streakLabel.text      = "Login Streak: " + dm.Streak + " day" + (dm.Streak == 1 ? "" : "s");
        if (loginRewardLabel != null) loginRewardLabel.text = streakDays != null && streakDays.Length > 0
            ? "+" + dm.LoginReward + " tokens"
            : "Daily Login Bonus: +" + dm.LoginReward + " " + Economy.TokenName;
        StyleStreak(dm);
        if (claimLoginButton != null)
        {
            claimLoginButton.interactable = !dm.LoginClaimed;
            Tint(claimLoginButton, !dm.LoginClaimed);
        }

        // Mission rows
        DailyManager.MissionDef[] defs = dm.GetTodayDefs();
        for (int i = 0; i < 3; i++)
        {
            if (i >= defs.Length) break;
            DailyManager.MissionDef def = defs[i];
            int progress = dm.GetProgress(def.id);
            bool complete = dm.IsComplete(def.id);
            bool claimed  = dm.IsClaimed(def.id);

            if (missionTitles[i]   != null) missionTitles[i].text   = def.title;
            if (missionDescs[i]    != null) missionDescs[i].text    = def.desc;
            if (missionProgress[i] != null) missionProgress[i].text = progress + "/" + def.goal + "  +" + def.reward + " tokens";
            if (missionBars != null && i < missionBars.Length && missionBars[i] != null)
                missionBars[i].fillAmount = def.goal > 0 ? Mathf.Clamp01((float)progress / def.goal) : 0f;
            if (missionClaim[i]    != null)
            {
                missionClaim[i].interactable = complete && !claimed;
                Tint(missionClaim[i], complete && !claimed);
            }
            if (missionStatus[i]   != null) missionStatus[i].text   = claimed ? "DONE" : (complete ? "CLAIM" : "IN PROGRESS");
        }
    }

    // 7-day streak boxes: green = claimed, orange = today (not claimed yet), gray = ahead.
    void StyleStreak(DailyManager dm)
    {
        if (streakDays == null || streakDays.Length == 0) return;
        int today = Mathf.Max(0, dm.Streak - 1) % streakDays.Length;   // which box is today
        for (int d = 0; d < streakDays.Length; d++)
        {
            Image box = streakDays[d];
            if (box == null) continue;
            bool done = d < today || (d == today && dm.LoginClaimed);
            bool isToday = d == today && !dm.LoginClaimed;
            box.color = done ? dayDoneColor : (isToday ? dayTodayColor : dayFutureColor);
            TMP_Text label = box.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "D" + (d + 1);
        }
    }

    // Green when it can be tapped, gray when it can't.
    static readonly Color ReadyGreen = new Color(0.18f, 0.62f, 0.28f);
    static readonly Color WaitGray   = new Color(0.29f, 0.31f, 0.38f);

    void Tint(UnityEngine.UI.Button b, bool ready)
    {
        var cb = b.colors;
        cb.normalColor   = Color.white;
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        b.colors = cb;
        if (b.image != null) b.image.color = ready ? ReadyGreen : WaitGray;
    }

    public void ClaimLogin()
    {
        DailyManager.Instance?.ClaimLoginReward();
        Refresh();
    }

    public void ClaimMission0() => ClaimMission(0);
    public void ClaimMission1() => ClaimMission(1);
    public void ClaimMission2() => ClaimMission(2);

    void ClaimMission(int index)
    {
        DailyManager dm = DailyManager.Instance;
        if (dm == null || dm.TodayMissions == null || index >= dm.TodayMissions.Length) return;
        dm.ClaimMission(dm.TodayMissions[index]);
        Refresh();
    }
}
