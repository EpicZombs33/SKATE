using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Puts everything you can spend / earn under the one SHOP button, as tabs:
///     [ SHOP ]  [ LOOT BOX ]  [ TOKENS ]  [ DAILY ]
/// The tab bar is added to the top of all four screens (replacing their titles); tapping a
/// tab switches screens, and each screen's CLOSE still goes back to the menu.
/// On the main menu the gift box (Daily) and the green + next to your tokens are hidden;
/// tapping your token count opens the TOKENS tab, and the "something to claim" red dot
/// shows on the SHOP button and the DAILY tab. The shop's own LOOT BOX button is hidden
/// (it's a tab now). Sets itself up on the main menu — no Inspector work.
/// </summary>
public class ShopHub : MonoBehaviour
{
    static readonly Color Active     = new Color(0.95f, 0.45f, 0.10f);   // orange (same as How To Play)
    static readonly Color Idle       = new Color(0.20f, 0.22f, 0.29f);   // slate
    static readonly Color Strip      = new Color(0.07f, 0.08f, 0.11f);
    static readonly Color ActiveText = new Color(1f, 0.92f, 0.55f);
    static readonly Color IdleText   = new Color(0.80f, 0.82f, 0.88f);

    const int SHOP = 0, LOOT = 1, TOKENS = 2, DAILY = 3;
    static readonly string[] Names = { "SHOP", "LOOT BOX", "TOKENS", "DAILY" };
    static readonly string[] Icons = { "ShopPreviews/back_classic", "Tour/icon_chest", "Tour/icon_skatecoin", "Tour/icon_daily" };

    ShopUI shop; LootBoxUI loot; TokenStoreUI tokens; DailyUI daily;
    readonly List<GameObject> claimDots = new List<GameObject>();
    TMP_FontAsset font;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "MainMenu" || FindAnyObjectByType<ShopHub>() != null) return;
        new GameObject("ShopHub").AddComponent<ShopHub>();
    }

    void Start()
    {
        shop   = FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        loot   = FindAnyObjectByType<LootBoxUI>(FindObjectsInactive.Include);
        tokens = FindAnyObjectByType<TokenStoreUI>(FindObjectsInactive.Include);
        daily  = FindAnyObjectByType<DailyUI>(FindObjectsInactive.Include);
        if (shop == null || shop.panel == null) { Debug.LogWarning("ShopHub: no ShopUI found."); return; }

        // The Daily and Loot Box scripts live ON their (hidden) panels, so their Awake —
        // which hides the panel — only ran the first time the panel opened, instantly closing
        // it again (DAILY dropped you back to the menu the first time). Wake them up now.
        Prewarm(daily != null ? daily.panel : null, daily);
        Prewarm(loot  != null ? loot.panel  : null, loot);

        var t = shop.panel.GetComponentInChildren<TMP_Text>(true);
        if (t != null) font = t.font;

        AddBar(shop.panel, SHOP, "ShopTitle");
        if (loot   != null && loot.panel   != null) AddBar(loot.panel,   LOOT,   "Title");
        if (tokens != null && tokens.panel != null)
        {
            AddBar(tokens.panel, TOKENS, "TokenTitle");
            // the balance bar sits right under the tabs on this screen — nudge it (and its text) down
            foreach (string n in new[] { "Safe/BalancePill", "Safe/TokenBalance" })
            {
                var t2 = tokens.panel.transform.Find(n) as RectTransform;
                if (t2 != null) t2.anchoredPosition += new Vector2(0f, -24f);   // just under the tabs, clear of the token packs
            }
        }
        if (daily  != null && daily.panel  != null) AddBar(daily.panel,  DAILY,  "Title");

        // the shop's own LOOT BOX button — it's a tab now
        Transform lb = shop.panel.transform.Find("Safe/LootBoxBtn");
        if (lb != null) lb.gameObject.SetActive(false);

        // ── main menu clean-up ──
        GameObject dailyBtn = FindNamed("DailyBtn");
        if (dailyBtn != null) dailyBtn.SetActive(false);
        GameObject plus = FindNamed("GetTokensButton");
        if (plus != null) plus.SetActive(false);
        if (tokens != null) tokens.openButton = null;   // its Close() used to switch the + back on

        // tapping the token count opens the TOKENS tab
        GameObject row = FindNamed("TokenRow");
        if (row != null)
        {
            var img = row.GetComponent<Image>(); if (img == null) img = row.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            var b = row.GetComponent<Button>(); if (b == null) b = row.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Click(); Switch(TOKENS); });
        }

        // red "something to claim" dot on the SHOP button (moved from the gift box)
        GameObject shopBtn = FindNamed("ShopButton");
        if (shopBtn != null) claimDots.Add(MakeDot(shopBtn.transform, new Vector2(-14, -14)));
    }

    static void Prewarm(GameObject panel, MonoBehaviour ui)
    {
        if (panel == null || ui == null || panel.activeSelf) return;
        if (!ui.transform.IsChildOf(panel.transform)) return;   // script lives elsewhere: already awake
        panel.SetActive(true);    // runs its Awake (which hides the panel again)
        panel.SetActive(false);
    }

    // ── switching ──
    void Switch(int index)
    {
        // open the new screen first, then close the others, so the menu never flashes through
        if (index == SHOP) shop.Open();
        if (index == LOOT   && loot   != null) loot.Open();
        if (index == TOKENS && tokens != null) tokens.Open();
        if (index == DAILY  && daily  != null) daily.Open();

        if (index != SHOP && shop.panel.activeSelf) shop.Close();
        if (index != LOOT   && loot   != null && loot.panel   != null && loot.panel.activeSelf)   loot.Close();
        if (index != TOKENS && tokens != null && tokens.panel != null && tokens.panel.activeSelf) tokens.Close();
        if (index != DAILY  && daily  != null && daily.panel  != null && daily.panel.activeSelf)  daily.Close();
        // (the shop's Close() shows the SHOP menu button again — it's behind the open screen)
    }

    float dotTimer;
    void Update()
    {
        dotTimer -= Time.unscaledDeltaTime;
        if (dotTimer > 0f) return;
        dotTimer = 0.5f;
        bool claim = DailyNotifyDot.HasSomethingToClaim();
        foreach (var d in claimDots) if (d != null && d.activeSelf != claim) d.SetActive(claim);
    }

    // ── building ──
    const float TabW = 200f, TabH = 68f, Gap = 8f;   // narrow enough to stay clear of the token count when centred

    void AddBar(GameObject panel, int screen, string titleName)
    {
        Transform root = panel.transform.Find("Safe") ?? panel.transform;
        Transform title = root.Find(titleName);
        if (title != null) title.gameObject.SetActive(false);   // the selected tab says where you are

        Sprite frame = Resources.Load<Sprite>("Tour/panel_frame_a");

        // dark framed strip holding the tabs, centred
        float stripW = Names.Length * TabW + (Names.Length - 1) * Gap + 24f;
        var strip = NewImage("ShopHubTabs", root, frame, Strip);
        var srt = (RectTransform)strip.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = new Vector2(0f, -92f);   // below the screen's orange/yellow border
        srt.sizeDelta = new Vector2(stripW, TabH + 20f);

        for (int i = 0; i < Names.Length; i++)
        {
            int idx = i;
            bool on = i == screen;
            var tab = NewImage("Tab_" + Names[i], srt, frame, on ? Active : Idle);
            var rt = (RectTransform)tab.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - (Names.Length - 1) * 0.5f) * (TabW + Gap), on ? 3f : 0f);   // selected one sits up a touch
            rt.sizeDelta = new Vector2(TabW, TabH);
            var b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Click(); if (idx != screen) Switch(idx); });

            // icon + label as one centred group (a layout row inside the tab)
            var row = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var crt = (RectTransform)row.transform;
            crt.SetParent(rt, false);
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(6f, 0f); crt.offsetMax = new Vector2(-6f, 0f);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 8f;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

            var icon = NewImage("Icon", crt, Resources.Load<Sprite>(Icons[i]), Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var ile = icon.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 32f; ile.preferredHeight = 32f;
            if (icon.sprite == null) icon.gameObject.SetActive(false);

            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(crt, false);
            var tx = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tx.font = font;
            tx.text = Names[i];
            tx.enableAutoSizing = false; tx.fontSize = 24;   // same size on every tab
            tx.fontStyle = FontStyles.Bold;
            tx.alignment = TextAlignmentOptions.Center;
            tx.color = on ? ActiveText : IdleText;
            tx.textWrappingMode = TextWrappingModes.NoWrap;
            tx.outlineWidth = 0.15f; tx.outlineColor = new Color32(0, 0, 0, 255);
            tx.raycastTarget = false;

            if (i == DAILY) claimDots.Add(MakeDot(rt, new Vector2(-6, -6)));
        }
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite != null && sprite.border != Vector4.zero) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.25f; }
        return img;
    }

    // a copy of the gift box's red dot, pinned to the top-right corner of a button
    GameObject MakeDot(Transform parent, Vector2 offset)
    {
        GameObject src = FindNamed("NotifyDot");
        var img = NewImage("ClaimDot", parent, null, new Color(0.9f, 0.15f, 0.2f));
        var srcImg = src != null ? src.GetComponent<Image>() : null;
        if (srcImg != null) { img.sprite = srcImg.sprite; img.color = srcImg.color; }
        img.raycastTarget = false;
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(32, 32);
        var le = img.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
        img.gameObject.SetActive(false);
        return img.gameObject;
    }

    static GameObject FindNamed(string name)
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    static void Click()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();
    }
}
