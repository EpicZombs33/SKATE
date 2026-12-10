using UnityEngine;

/// <summary>
/// Shows a red dot on the DAILY button when there's something to claim
/// (the login bonus or a finished mission). Checks twice a second.
/// Added by Tools > Tidy Main Menu - Daily Dot.
/// </summary>
public class DailyNotifyDot : MonoBehaviour
{
    public GameObject dot;

    float timer;

    void OnEnable() { Check(); }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.5f;
        Check();
    }

    void Check()
    {
        if (dot == null) return;
        dot.SetActive(HasSomethingToClaim());
    }

    public static bool HasSomethingToClaim()   // public: ShopHub shows the same dot on SHOP / DAILY
    {
        DailyManager dm = DailyManager.Instance;
        if (dm == null) return false;
        if (!dm.LoginClaimed) return true;

        DailyManager.MissionDef[] defs = dm.GetTodayDefs();
        if (defs == null) return false;
        foreach (var def in defs)
            if (dm.IsComplete(def.id) && !dm.IsClaimed(def.id)) return true;
        return false;
    }
}
