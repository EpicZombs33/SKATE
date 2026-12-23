using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// HOLIDAY EVENT (limited time): wins during the event unlock the Christmas bundle, one piece at a time:
/// 3 wins = Holly wheels + Candy Cane trucks, 6 = Christmas card back, 8 = Santa hat, 10 = Christmas deck.
/// A small banner sits on the main menu under the OLLIE RUN button; tapping it opens the details.
/// After the event ends the banner disappears; anyone who earned the deck keeps it.
/// </summary>
public class HolidayEvent : MonoBehaviour
{
    public const string DeckId = "deck_holiday";
    public const int Goal = 10;
    static readonly System.DateTime EventStart = new System.DateTime(2026, 12, 12);
    static readonly System.DateTime EventEnd   = new System.DateTime(2027, 1, 5);     // ends at midnight Jan 4 -> 5
    const string KeyWins = "holiday26_wins";

    public static bool Active { get { var n = System.DateTime.Now; return n >= EventStart && n < EventEnd; } }
    public static int Wins => Mathf.Min(Goal, PlayerPrefs.GetInt(KeyWins, 0));
    public static bool Earned => PlayerPrefs.GetInt("own_" + DeckId, 0) == 1;

    struct Reward { public int wins; public string[] ids; public string name, where; }
    static readonly Reward[] Rewards =
    {
        new Reward { wins = 3,  ids = new[] { "wheels_xmas", "trucks_xmas" }, name = "Holly Wheels + Candy Cane Trucks", where = "Wheels / Trucks" },
        new Reward { wins = 6,  ids = new[] { "back_holiday" },              name = "Christmas Card Back",             where = "Backs" },
        new Reward { wins = 8,  ids = new[] { "hat_santa" },                 name = "Santa Hat",                       where = "Hats" },
        new Reward { wins = 10, ids = new[] { DeckId },                      name = "Gingerbread Deck",                where = "Deck" },
    };

    /// <summary>The Christmas bundle pieces (shop hides them unless owned).</summary>
    public static bool IsBundleItem(string id)
    {
        foreach (var r in Rewards) foreach (var i in r.ids) if (i == id) return true;
        return false;
    }

    static int NextGoal() { foreach (var r in Rewards) if (Wins < r.wins) return r.wins; return Goal; }
    public static int DaysLeft => Mathf.Max(0, (int)System.Math.Ceiling((EventEnd - System.DateTime.Now).TotalDays));

    /// <summary>Call when the human wins a match.</summary>
    public static void OnWin()
    {
        if (!Active || Earned) return;
        int w = PlayerPrefs.GetInt(KeyWins, 0) + 1;
        PlayerPrefs.SetInt(KeyWins, w);
        PlayerPrefs.Save();
        bool gave = false;
        foreach (var r in Rewards)
        {
            if (w < r.wins) continue;
            bool any = false;
            foreach (var id in r.ids) if (ShopInventory.Give(id)) any = true;
            if (any) { gave = true; AchievementToast.Show(r.name, "Unlocked! Find it in Shop > " + r.where + ".", 0, "HOLIDAY EVENT!"); }
        }
        if (!gave) AchievementToast.Show("Holiday Event", w + " / " + NextGoal() + " wins", 0, "HOLIDAY EVENT");
    }

    // ── main menu banner ────────────────────────────────────────
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "MainMenu" || !Active) return;
        if (FindAnyObjectByType<HolidayEvent>() != null) return;
        new GameObject("HolidayEvent").AddComponent<HolidayEvent>();
    }

    static readonly Color Slate = new Color(0.15f, 0.16f, 0.22f);
    static readonly Color Red   = new Color(0.80f, 0.14f, 0.20f);
    static readonly Color Gold  = new Color(1f, 0.80f, 0.20f);

    TMP_FontAsset font;
    RectTransform banner, anchorBtn, popup;
    TMP_Text bannerText;
    int tries;

    void Start()
    {
        var play = GameObject.Find("PlayButton");
        if (play != null) { var l = play.GetComponentInChildren<TMP_Text>(true); if (l != null) font = l.font; }
    }

    void LateUpdate()
    {
        // build the same frame the OLLIE RUN button appears (LateUpdate runs after it's made)
        if (banner == null && tries <= 120)
        {
            tries++;
            var ob = GameObject.Find("OllieRunButton");
            if (ob != null) { anchorBtn = (RectTransform)ob.transform; BuildBanner((RectTransform)anchorBtn.parent); }
        }
        if (banner != null && anchorBtn != null)
            banner.anchoredPosition = anchorBtn.anchoredPosition + new Vector2(0f, -(anchorBtn.rect.height + 12f));
        if (bannerText != null)
            bannerText.text = Earned ? "CHRISTMAS BUNDLE\n<color=#7CE38B>UNLOCKED</color>" : "HOLIDAY EVENT\n<color=#FFFFFF>" + Wins + "/" + NextGoal() + " wins</color>";
    }

    void BuildBanner(RectTransform parent)
    {
        banner = Box(parent, "HolidayBanner", Gold, new Vector2(196f, 64f));
        var inner = Box(banner, "Inner", Slate, Vector2.zero);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one; inner.offsetMin = new Vector2(4f, 4f); inner.offsetMax = new Vector2(-4f, -4f);
        inner.GetComponent<Image>().raycastTarget = false;
        var icon = new GameObject("Deck", typeof(RectTransform), typeof(Image));
        var irt = (RectTransform)icon.transform; irt.SetParent(inner, false);
        irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f); irt.pivot = new Vector2(0f, 0.5f);
        irt.anchoredPosition = new Vector2(8f, 0f); irt.sizeDelta = new Vector2(16f, 48f);
        var ii = icon.GetComponent<Image>(); ii.sprite = Resources.Load<Sprite>("ShopPreviews/" + DeckId); ii.preserveAspect = true; ii.raycastTarget = false;
        bannerText = Label(inner, "", 21, Gold);
        var trt = bannerText.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(32f, 2f); trt.offsetMax = new Vector2(-6f, -2f);
        bannerText.alignment = TextAlignmentOptions.MidlineLeft;
        bannerText.enableAutoSizing = true; bannerText.fontSizeMin = 12f; bannerText.fontSizeMax = 20f;   // always fits the box
        bannerText.overflowMode = TextOverflowModes.Truncate;
        banner.gameObject.AddComponent<Button>().onClick.AddListener(() => { SoundManager.Instance?.PlayButtonClick(); OpenPopup(); });
    }

    void OpenPopup()
    {
        if (popup != null) { Destroy(popup.gameObject); popup = null; }
        var canvas = banner.GetComponentInParent<Canvas>().rootCanvas;
        popup = Box((RectTransform)canvas.transform, "HolidayPopup", new Color(0f, 0f, 0f, 0.75f), Vector2.zero);
        popup.anchorMin = Vector2.zero; popup.anchorMax = Vector2.one; popup.offsetMin = popup.offsetMax = Vector2.zero;
        popup.SetAsLastSibling();

        var frame = Box(popup, "Frame", Red, new Vector2(1000f, 620f));
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f); frame.anchoredPosition = Vector2.zero;
        var inner = Box(frame, "Inner", Slate, Vector2.zero);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one; inner.offsetMin = new Vector2(8f, 8f); inner.offsetMax = new Vector2(-8f, -8f);

        var title = Label(inner, "HOLIDAY EVENT", 64, Gold);
        Pos(title.rectTransform, new Vector2(0f, 236f), new Vector2(900f, 80f));
        string body = Earned
            ? "You unlocked the whole Christmas bundle!\nFind it all in the <color=#F2C232>Shop</color>."
            : RewardList();
        var t = Label(inner, body, 34, Color.white);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.fontSize = 28; t.alignment = TextAlignmentOptions.Left;
        Pos(t.rectTransform, new Vector2(140f, 70f), new Vector2(640f, 230f));

        var deck = new GameObject("DeckArt", typeof(RectTransform), typeof(Image));
        var drt = (RectTransform)deck.transform; drt.SetParent(inner, false);
        drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
        drt.anchoredPosition = new Vector2(-330f, 40f); drt.sizeDelta = new Vector2(13f * 7f, 42f * 7f);
        var di = deck.GetComponent<Image>(); di.sprite = Resources.Load<Sprite>("ShopPreviews/" + DeckId); di.preserveAspect = true;

        // progress bar
        var bar = Box(inner, "Bar", new Color(0.08f, 0.09f, 0.12f), new Vector2(620f, 36f));
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f); bar.anchoredPosition = new Vector2(140f, -70f);
        var fill = Box(bar, "Fill", Red, Vector2.zero);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(Wins / (float)Goal, 1f); fill.offsetMin = new Vector2(3f, 3f); fill.offsetMax = new Vector2(-3f, -3f);
        var pt = Label(inner, Wins + " / " + Goal + " wins   ·   " + DaysLeft + " day" + (DaysLeft == 1 ? "" : "s") + " left", 30, new Color(0.78f, 0.80f, 0.88f));
        Pos(pt.rectTransform, new Vector2(140f, -120f), new Vector2(700f, 50f));

        var close = Box(inner, "CloseBtn", Gold, new Vector2(320f, 90f));
        close.anchorMin = close.anchorMax = close.pivot = new Vector2(0.5f, 0.5f); close.anchoredPosition = new Vector2(0f, -220f);
        var ci = Box(close, "Inner", Slate, Vector2.zero);
        ci.anchorMin = Vector2.zero; ci.anchorMax = Vector2.one; ci.offsetMin = new Vector2(6f, 6f); ci.offsetMax = new Vector2(-6f, -6f);
        ci.GetComponent<Image>().raycastTarget = false;
        var ct = Label(ci, "CLOSE", 40, Color.white);
        var crt = ct.rectTransform; crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;
        close.gameObject.AddComponent<Button>().onClick.AddListener(() => { SoundManager.Instance?.PlayButtonClick(); Destroy(popup.gameObject); popup = null; });
    }

    static string RewardList()
    {
        string s = "Win games before Jan 4 to unlock the\n<color=#F2C232>Christmas bundle</color>:\n";
        foreach (var r in Rewards)
        {
            bool got = Wins >= r.wins;
            s += (got ? "<color=#7CE38B>" : "<color=#BEC3D2>") + r.wins + " wins  " + r.name + (got ? "  - GOT IT" : "") + "</color>\n";
        }
        return s.TrimEnd('\n');
    }

    // ── tiny builders ──
    static RectTransform Box(RectTransform parent, string name, Color c, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = c;
        return rt;
    }

    static void Pos(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    TMP_Text Label(RectTransform parent, string body, float size, Color c)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = body; t.fontSize = size; t.color = c; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
        return t;
    }
}
