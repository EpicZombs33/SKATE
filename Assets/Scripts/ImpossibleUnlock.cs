using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Impossible mode unlock: reach Level 15 AND win 10 games on Hard, or buy it early for 7,500 tokens.
/// Tapping the locked Impossible button opens a popup with your progress and the buy button.
/// </summary>
public static class ImpossibleUnlock
{
    public const int LevelNeeded = 15, HardWinsNeeded = 10, Price = 7500;

    const string KeyBought    = "impossible_bought";
    const string KeyAnnounced = "impossible_announced";
    const string KeyHardWins  = "ach_stat_hard_wins";

    /// <summary>Games won on Hard. Counting started in Build 11, so an earlier Hard win counts as 1.</summary>
    public static int HardWins
    {
        get
        {
            int n = PlayerPrefs.GetInt(KeyHardWins, 0);
            if (n == 0 && AchievementManager.IsUnlocked("win_hard")) n = 1;
            return n;
        }
    }

    public static void AddHardWin()
    {
        PlayerPrefs.SetInt(KeyHardWins, HardWins + 1);
        PlayerPrefs.Save();
    }

    public static bool Earned => PlayerProfile.Level >= LevelNeeded && HardWins >= HardWinsNeeded;
    public static bool IsUnlocked => Earned || PlayerPrefs.GetInt(KeyBought, 0) == 1;

    /// <summary>Called after a match: shows a banner the first time the requirements are met.</summary>
    public static void CheckEarned()
    {
        if (!Earned || PlayerPrefs.GetInt(KeyAnnounced, 0) == 1) return;
        PlayerPrefs.SetInt(KeyAnnounced, 1);
        PlayerPrefs.Save();
        if (PlayerPrefs.GetInt(KeyBought, 0) == 1) return;     // already had it
        AchievementToast.Show("Impossible Mode", "Level " + LevelNeeded + " and " + HardWinsNeeded +
                              " Hard wins. You earned it!", 0, "UNLOCKED!");
    }

    // ═════════════════ popup ═════════════════
    static GameObject popup;

    public static void ShowPopup(Canvas canvas, TMP_Text fontSource)
    {
        if (popup != null || canvas == null) return;
        RectTransform parent = (RectTransform)canvas.rootCanvas.transform;
        TMP_FontAsset font = fontSource != null ? fontSource.font : null;

        popup = new GameObject("ImpossibleUnlockPopup", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var root = (RectTransform)popup.transform;
        root.SetParent(parent, false);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var c = popup.GetComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 320;                                 // above the menus, below banners (450)

        var dim = NewRect("Dim", root);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0.02f, 0.75f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        var frame = NewRect("Panel", root);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
        frame.sizeDelta = new Vector2(1000f, 600f);
        frame.gameObject.AddComponent<Image>().color = new Color(0.94f, 0.72f, 0.16f);
        var inner = NewRect("Inner", frame);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(8f, 8f); inner.offsetMax = new Vector2(-8f, -8f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.086f, 0.094f, 0.14f);

        int level = PlayerProfile.Level, wins = HardWins, coins = Economy.Coins;
        string Tick(bool ok) => ok ? "<color=#7CFC7C>DONE</color>" : "";

        MakeText(inner, "IMPOSSIBLE MODE IS LOCKED", 54, new Color(0.96f, 0.84f, 0.35f), new Vector2(0f, 220f), new Vector2(940f, 70f), font);
        MakeText(inner, "Unlock it by reaching Level " + LevelNeeded + " and winning " + HardWinsNeeded + " games on Hard.",
             32, new Color(0.84f, 0.86f, 0.92f), new Vector2(0f, 140f), new Vector2(920f, 90f), font);
        MakeText(inner, "Level:  " + Mathf.Min(level, LevelNeeded) + " / " + LevelNeeded + "   " + Tick(level >= LevelNeeded),
             38, Color.white, new Vector2(0f, 60f), new Vector2(900f, 52f), font);
        MakeText(inner, "Hard wins:  " + Mathf.Min(wins, HardWinsNeeded) + " / " + HardWinsNeeded + "   " + Tick(wins >= HardWinsNeeded),
             38, Color.white, new Vector2(0f, 6f), new Vector2(900f, 52f), font);

        bool canBuy = coins >= Price;
        TMP_Text note = MakeText(inner, "Or unlock it now for " + Price.ToString("N0") + " tokens (you have " + coins.ToString("N0") + ").",
             30, new Color(0.67f, 0.68f, 0.75f), new Vector2(0f, -70f), new Vector2(920f, 50f), font);

        MakeButton(inner, "NOT YET", new Vector2(-230f, -195f), new Color(0.23f, 0.24f, 0.31f), font, Close);
        MakeButton(inner, canBuy ? "UNLOCK  " + Price.ToString("N0") : "NEED " + Price.ToString("N0"),
               new Vector2(230f, -195f), canBuy ? new Color(0.62f, 0.44f, 0.08f) : new Color(0.3f, 0.3f, 0.34f), font, () =>
        {
            if (!Economy.TrySpend(Price))
            {
                note.text = "<color=#FF6B6B>You need " + Price.ToString("N0") + " tokens to unlock it.</color>";
                if (SoundManager.Instance != null) SoundManager.Instance.PlayCardDenied();
                return;
            }
            PlayerPrefs.SetInt(KeyBought, 1);
            PlayerPrefs.Save();
            Close();
            AchievementToast.Show("Impossible Mode", "Unlocked. Good luck out there!", 0, "UNLOCKED!");
        });
    }

    static void Close()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
        if (popup != null) Object.Destroy(popup);
        popup = null;
    }

    static RectTransform NewRect(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static TMP_Text MakeText(RectTransform parent, string body, float size, Color col, Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
    {
        var rt = NewRect("Text", parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = body; t.fontSize = size; t.color = col;
        t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static void MakeButton(RectTransform parent, string label, Vector2 pos, Color fill, TMP_FontAsset font,
                       UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect("Btn", parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(400f, 110f);
        rt.gameObject.AddComponent<Image>().color = fill;
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        MakeText(rt, label, 34, Color.white, Vector2.zero, new Vector2(380f, 90f), font);
    }
}
