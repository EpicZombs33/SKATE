using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the MainMenu scene open: Tools > Add Shop Panel
///
/// Builds the shop screen (scrollable item list with BUY/EQUIP buttons + coin
/// balance), adds a SHOP button to the menu's button column, and a coin label
/// to the menu. Safe to run more than once (cleans up its own objects first).
/// </summary>
public static class ShopPanelBuilder
{
    [MenuItem("Tools/Add Shop Panel")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the MainMenu scene first."); return; }

        // ── Cleanup previous run ───────────────────────────────────
        foreach (var old in Object.FindObjectsByType<ShopUI>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old);
        DestroyByName("ShopPanel");
        DestroyByName("ShopController");
        DestroyByName("ShopButton");
        DestroyByName("MenuCoinLabel");

        // ══ Shop panel (solid dark) ══════════════════════════════════
        GameObject panel = MakePanel("ShopPanel", new Color(0.05f, 0.05f, 0.05f, 1f), canvas.transform);

        // Title
        GameObject title = MakeLabel("ShopTitle", "SHOP", 64, panel.transform);
        RectTransform tRT = title.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0f, 0.88f); tRT.anchorMax = new Vector2(1f, 1f);
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;

        // Coin balance
        GameObject coin = MakeLabel("ShopCoinText", "0 Skate Tokens", 30, panel.transform);
        coin.GetComponent<TextMeshProUGUI>().color = new Color(1f, 0.84f, 0.3f);
        RectTransform coinRT = coin.GetComponent<RectTransform>();
        coinRT.anchorMin = new Vector2(0.1f, 0.82f); coinRT.anchorMax = new Vector2(0.9f, 0.89f);
        coinRT.offsetMin = coinRT.offsetMax = Vector2.zero;

        // ── Scroll view ─────────────────────────────────────────────
        GameObject scrollGO = new GameObject("ScrollView", typeof(RectTransform));
        scrollGO.transform.SetParent(panel.transform, false);
        ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
        scrollGO.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
        RectTransform scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.05f, 0.12f); scrollRT.anchorMax = new Vector2(0.95f, 0.73f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        sr.horizontal = false;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollGO.transform, false);
        viewport.AddComponent<RectMask2D>();
        RectTransform vpRT = viewport.GetComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        sr.viewport = vpRT;

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1); contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1f);
        contentRT.offsetMin = contentRT.offsetMax = Vector2.zero;
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6; vlg.padding = new RectOffset(10, 10, 10, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = contentRT;

        // ── Row template ────────────────────────────────────────────
        GameObject row = new GameObject("EntryPrefab", typeof(RectTransform));
        row.transform.SetParent(content.transform, false);
        row.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 96);
        LayoutElement rowLE = row.AddComponent<LayoutElement>();
        rowLE.minHeight = 96; rowLE.preferredHeight = 96;
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(16, 16, 8, 8); hlg.spacing = 18;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        MakeSwatch("Swatch", row.transform, 64);
        MakeRowText("Name",     row.transform, 30, TextAlignmentOptions.MidlineLeft,  520f, FontStyles.Bold,   Color.white);
        MakeRowText("Category", row.transform, 22, TextAlignmentOptions.MidlineLeft,  300f, FontStyles.Normal, new Color(1,1,1,0.5f));
        MakeActionButton("ActionButton", row.transform);
        row.SetActive(false);

        // ── Close button ────────────────────────────────────────────
        GameObject closeBtn = MakeButton("ShopCloseButton", "CLOSE", new Color(0.6f, 0.1f, 0.1f), panel.transform);
        RectTransform cbRT = closeBtn.GetComponent<RectTransform>();
        cbRT.anchorMin = new Vector2(0.5f, 0.02f); cbRT.anchorMax = new Vector2(0.5f, 0.02f);
        cbRT.anchoredPosition = Vector2.zero; cbRT.sizeDelta = new Vector2(280, 65);

        panel.SetActive(false);

        // ── ShopUI controller ───────────────────────────────────────
        GameObject controller = new GameObject("ShopController");
        ShopUI shop = controller.AddComponent<ShopUI>();
        shop.panel         = panel;
        shop.contentParent = content.transform;
        shop.entryPrefab   = row;
        shop.coinText      = coin.GetComponent<TextMeshProUGUI>();

        // ── Category tabs (one per ShopCategory, in enum order) ──
        // 9 tabs — split into two rows so they don't get too small on screen
        string[] tabNames = { "Backs", "Tables", "Cards", "Tracker", "Power", "Skater", "Deck", "Trucks", "Wheels" };

        // Row 1: first 5 tabs
        GameObject tabRow = new GameObject("Tabs", typeof(RectTransform));
        tabRow.transform.SetParent(panel.transform, false);
        RectTransform trRT = tabRow.GetComponent<RectTransform>();
        trRT.anchorMin = new Vector2(0.04f, 0.78f); trRT.anchorMax = new Vector2(0.96f, 0.825f);
        trRT.offsetMin = trRT.offsetMax = Vector2.zero;
        HorizontalLayoutGroup tlg = tabRow.AddComponent<HorizontalLayoutGroup>();
        tlg.spacing = 8; tlg.childAlignment = TextAnchor.MiddleCenter;
        tlg.childControlWidth = true;  tlg.childForceExpandWidth = true;
        tlg.childControlHeight = true; tlg.childForceExpandHeight = true;

        // Row 2: last 4 tabs
        GameObject tabRow2 = new GameObject("Tabs2", typeof(RectTransform));
        tabRow2.transform.SetParent(panel.transform, false);
        RectTransform trRT2 = tabRow2.GetComponent<RectTransform>();
        trRT2.anchorMin = new Vector2(0.04f, 0.745f); trRT2.anchorMax = new Vector2(0.96f, 0.788f);
        trRT2.offsetMin = trRT2.offsetMax = Vector2.zero;
        HorizontalLayoutGroup tlg2 = tabRow2.AddComponent<HorizontalLayoutGroup>();
        tlg2.spacing = 8; tlg2.childAlignment = TextAnchor.MiddleCenter;
        tlg2.childControlWidth = true;  tlg2.childForceExpandWidth = true;
        tlg2.childControlHeight = true; tlg2.childForceExpandHeight = true;

        // First 5 tabs go in row 1, last 4 in row 2
        const int row1Count = 5;
        Button[] tabs = new Button[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            Transform parent = i < row1Count ? tabRow.transform : tabRow2.transform;
            GameObject tb = MakeButton("Tab" + i, tabNames[i], new Color(0.18f, 0.18f, 0.18f), parent);
            TMP_Text lbl = tb.GetComponentInChildren<TMP_Text>();
            if (lbl != null) lbl.fontSize = 24;
            tabs[i] = tb.GetComponent<Button>();
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(
                tabs[i].onClick,
                (UnityEngine.Events.UnityAction<int>)System.Delegate.CreateDelegate(
                    typeof(UnityEngine.Events.UnityAction<int>), shop, "ShowCategory"),
                i);
        }
        shop.tabs = tabs;

        // ── SHOP open button (in the menu's button column) ──────────
        Transform group = FindByName("ButtonGroup");
        Transform shopParent = group != null ? group : canvas.transform;
        GameObject shopBtn = MakeButton("ShopButton", "SHOP", new Color(0.5f, 0.4f, 0.12f), shopParent);
        shopBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 80);
        if (group != null) shopBtn.transform.SetSiblingIndex(2);   // after PLAY, ACHIEVEMENTS
        shop.openButton = shopBtn;

        // ── Menu coin label (top-left) ──────────────────────────────
        GameObject menuCoin = MakeLabel("MenuCoinLabel", "0 Skate Tokens", 30, canvas.transform);
        menuCoin.GetComponent<TextMeshProUGUI>().color = new Color(1f, 0.84f, 0.3f);
        menuCoin.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
        menuCoin.AddComponent<CoinDisplay>();
        RectTransform mcRT = menuCoin.GetComponent<RectTransform>();
        mcRT.anchorMin = new Vector2(0f, 1f); mcRT.anchorMax = new Vector2(0f, 1f);
        mcRT.pivot = new Vector2(0f, 1f); mcRT.anchoredPosition = new Vector2(40, -30);
        mcRT.sizeDelta = new Vector2(400, 60);

        // ── Wire buttons ────────────────────────────────────────────
        AddClick(shopBtn.GetComponent<Button>(), shop, "Open");
        AddClick(closeBtn.GetComponent<Button>(), shop, "Close");

        EditorUtility.SetDirty(shop);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("Shop panel built, wired, and saved. SHOP button added to the menu.");
        Selection.activeGameObject = controller;
    }

    // ── Helpers ───────────────────────────────────────────────────
    static GameObject MakePanel(string name, Color bg, Transform parent)
    {
        GameObject p = new GameObject(name, typeof(RectTransform));
        p.transform.SetParent(parent, false);
        p.AddComponent<Image>().color = bg;
        Stretch(p.GetComponent<RectTransform>());
        return p;
    }

    static GameObject MakeLabel(string name, string text, int size, Transform parent)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = g.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        return g;
    }

    static GameObject MakeButton(string name, string label, Color color, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = color;
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 65);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 32; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());
        return b;
    }

    static void MakeSwatch(string name, Transform parent, float size)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        g.AddComponent<Image>().color = Color.white;
        g.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
    }

    static void MakeRowText(string name, Transform parent, float size,
                            TextAlignmentOptions align, float width, FontStyles style, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        t.text = name; t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = color;
        g.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 80);
    }

    static void MakeActionButton(string name, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = new Color(0.2f, 0.55f, 0.25f);
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(260, 68);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = "BUY"; tmp.fontSize = 26; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());
    }

    static void AddClick(Button btn, MonoBehaviour target, string method)
    {
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(
            btn.onClick,
            (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction), target, method));
    }

    static Transform FindByName(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == name) return t;
        return null;
    }

    static void DestroyByName(string name)
    {
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go != null && go.name == name) Object.DestroyImmediate(go);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
