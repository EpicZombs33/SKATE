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
        if (loginRewardLabel != null) loginRewardLabel.text = "Daily Login Bonus: +" + dm.LoginReward + " " + Economy.TokenName;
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
            if (missionClaim[i]    != null)
            {
                missionClaim[i].interactable = complete && !claimed;
                Tint(missionClaim[i], complete && !claimed);
            }
            if (missionStatus[i]   != null) missionStatus[i].text   = claimed ? "DONE" : (complete ? "CLAIM" : "IN PROGRESS");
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
