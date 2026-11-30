#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Add Loot Box Panel
/// Builds the loot box button and panel in the MainMenu scene.
/// </summary>
public static class LootBoxBuilder
{
    [MenuItem("Tools/Add Loot Box Panel")]
    static void Build()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found in scene."); return; }

        // ── Remove old panel if rebuilding ──
        var existing = canvas.transform.Find("LootBoxPanel");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Color dark   = new Color(0.08f, 0.09f, 0.13f, 0.97f);
        Color accent = new Color(0.95f, 0.78f, 0.20f);   // gold
        Color btn    = new Color(0.15f, 0.17f, 0.24f, 1f);

        // ── Panel ──────────────────────────────────────────────────
        GameObject panelGO = MakePanel(canvas.transform, "LootBoxPanel", dark);
        RectTransform panelRT = panelGO.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.2f, 0.1f);
        panelRT.anchorMax = new Vector2(0.8f, 0.9f);
        panelRT.offsetMin = panelRT.offsetMax = Vector2.zero;
        panelGO.SetActive(false);

        LootBoxUI ui = panelGO.AddComponent<LootBoxUI>();
        ui.panel = panelGO;

        // Title
        MakeLabel(panelGO.transform, "Title", "LOOT BOX", 36, accent,
            new Vector2(0, 0.82f), new Vector2(1, 0.95f));

        // Cost label
        ui.costLabel = MakeLabel(panelGO.transform, "CostLabel",
            "Cost: " + LootBoxManager.Cost + " " + Economy.TokenName,
            22, Color.white, new Vector2(0, 0.70f), new Vector2(1, 0.82f));

        // Balance label
        ui.balanceLabel = MakeLabel(panelGO.transform, "BalanceLabel", "", 20,
            new Color(0.7f, 0.95f, 0.7f), new Vector2(0, 0.60f), new Vector2(1, 0.70f));

        // Color swatch
        GameObject swatch = new GameObject("ColorSwatch", typeof(RectTransform), typeof(Image));
        swatch.transform.SetParent(panelGO.transform, false);
        RectTransform swRT = swatch.GetComponent<RectTransform>();
        swRT.anchorMin = new Vector2(0.35f, 0.38f);
        swRT.anchorMax = new Vector2(0.65f, 0.58f);
        swRT.offsetMin = swRT.offsetMax = Vector2.zero;
        ui.colorSwatch = swatch.GetComponent<Image>();
        swatch.SetActive(false);

        // Result label
        ui.resultLabel = MakeLabel(panelGO.transform, "ResultLabel",
            "Press OPEN to try your luck!", 24, Color.white,
            new Vector2(0, 0.12f), new Vector2(1, 0.40f));

        // Open button
        ui.openButton = MakeButton(panelGO.transform, "OpenBtn", "OPEN", 26, accent, btn,
            new Vector2(0.1f, 0.01f), new Vector2(0.55f, 0.13f));
        UnityEventTools.AddPersistentListener(ui.openButton.onClick, ui.OnOpenPressed);

        // Close button
        Button closeBtn = MakeButton(panelGO.transform, "CloseBtn", "CLOSE", 22, Color.white, btn,
            new Vector2(0.6f, 0.01f), new Vector2(0.9f, 0.13f));
        UnityEventTools.AddPersistentListener(closeBtn.onClick, ui.Close);

        // ── Loot Box button in menu ────────────────────────────────
        AddMenuButton(canvas, ui, "LOOT BOX");

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("Loot Box panel built. Save the scene.");
    }

    static void AddMenuButton(Canvas canvas, LootBoxUI ui, string label)
    {
        Transform btnGroup = FindButtonGroup(canvas);
        if (btnGroup == null)
        {
            Debug.LogWarning("Could not find ButtonGroup — place the LOOT BOX button manually.");
            return;
        }

        // Copy height from the first existing button so it matches
        float height = GetExistingButtonHeight(btnGroup);

        Color btnColor = new Color(0.15f, 0.17f, 0.24f, 1f);
        Color gold     = new Color(0.95f, 0.78f, 0.20f);
        Button btn = MakeMenuButton(btnGroup, "LootBoxBtn", label, gold, btnColor, height);
        UnityEventTools.AddPersistentListener(btn.onClick, ui.Open);
    }

    static Transform FindButtonGroup(Canvas canvas)
    {
        // Search common paths used by the existing builders
        string[] paths = { "MainMenuPanel/ButtonGroup", "ButtonGroup", "MainMenuPanel" };
        foreach (string p in paths)
        {
            Transform t = canvas.transform.Find(p);
            if (t != null) return t;
        }
        // Fallback: look for any child that has multiple Button children
        foreach (Transform child in canvas.transform)
        {
            if (child.GetComponentsInChildren<Button>().Length >= 2)
                return child;
        }
        return null;
    }

    static float GetExistingButtonHeight(Transform group)
    {
        foreach (Transform child in group)
        {
            var le = child.GetComponent<LayoutElement>();
            if (le != null && le.preferredHeight > 0) return le.preferredHeight;
            var rt = child.GetComponent<RectTransform>();
            if (rt != null && rt.rect.height > 10) return rt.rect.height;
        }
        return 80f;
    }

    static Button MakeMenuButton(Transform parent, string name, string label,
        Color textColor, Color bgColor, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0, height);

        var txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txt.transform.SetParent(go.transform, false);
        var tRT = txt.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;
        var tmp = txt.GetComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 26; tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        return go.GetComponent<Button>();
    }

    // ── Helpers ───────────────────────────────────────────────────

    static GameObject MakePanel(Transform parent, string name, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bg;
        return go;
    }

    static TMP_Text MakeLabel(Transform parent, string name, string text, int size,
        Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    static Button MakeButton(Transform parent, string name, string label, int size,
        Color textColor, Color bgColor, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = bgColor;
        var txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txt.transform.SetParent(go.transform, false);
        var tRT = txt.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;
        var tmp = txt.GetComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = size; tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        return go.GetComponent<Button>();
    }
}
#endif
