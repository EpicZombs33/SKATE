#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Add Daily Panel
/// Builds the daily login / missions button and panel in the MainMenu scene.
/// Also adds a DailyManager GameObject (persistent across scenes).
/// </summary>
public static class DailyBuilder
{
    [MenuItem("Tools/Add Daily Panel")]
    static void Build()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found in scene."); return; }

        // ── DailyManager singleton ─────────────────────────────────
        DailyManager dm = Object.FindObjectOfType<DailyManager>();
        if (dm == null)
        {
            var dmGO = new GameObject("DailyManager");
            dm = dmGO.AddComponent<DailyManager>();
        }

        // ── Remove old panel ───────────────────────────────────────
        var existing = canvas.transform.Find("DailyPanel");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Color dark   = new Color(0.08f, 0.09f, 0.13f, 0.97f);
        Color accent = new Color(0.30f, 0.75f, 1.00f);   // sky blue
        Color gold   = new Color(0.95f, 0.78f, 0.20f);
        Color btn    = new Color(0.15f, 0.17f, 0.24f, 1f);
        Color green  = new Color(0.25f, 0.80f, 0.35f);

        // ── Panel ──────────────────────────────────────────────────
        GameObject panelGO = MakePanel(canvas.transform, "DailyPanel", dark);
        RectTransform panelRT = panelGO.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.05f, 0.05f);
        panelRT.anchorMax = new Vector2(0.95f, 0.95f);
        panelRT.offsetMin = panelRT.offsetMax = Vector2.zero;
        panelGO.SetActive(false);

        DailyUI ui = panelGO.AddComponent<DailyUI>();
        ui.panel = panelGO;

        // Title
        MakeLabel(panelGO.transform, "Title", "DAILY REWARDS", 36, accent,
            new Vector2(0, 0.88f), new Vector2(1, 0.99f));

        // ── Login section ──────────────────────────────────────────
        ui.streakLabel = MakeLabel(panelGO.transform, "StreakLabel", "Login Streak: 0 days",
            22, gold, new Vector2(0.02f, 0.76f), new Vector2(0.70f, 0.88f));

        ui.loginRewardLabel = MakeLabel(panelGO.transform, "LoginRewardLabel", "",
            20, Color.white, new Vector2(0.02f, 0.68f), new Vector2(0.70f, 0.78f));

        ui.claimLoginButton = MakeButton(panelGO.transform, "ClaimLoginBtn", "CLAIM LOGIN", 20,
            Color.white, green, new Vector2(0.72f, 0.69f), new Vector2(0.98f, 0.87f));
        UnityEventTools.AddPersistentListener(ui.claimLoginButton.onClick, ui.ClaimLogin);

        // Divider label
        MakeLabel(panelGO.transform, "MissionHeader", "TODAY'S MISSIONS", 22, accent,
            new Vector2(0, 0.61f), new Vector2(1, 0.69f));

        // ── 3 Mission rows ─────────────────────────────────────────
        UnityAction[] claimActions = { ui.ClaimMission0, ui.ClaimMission1, ui.ClaimMission2 };

        for (int i = 0; i < 3; i++)
        {
            float top    = 0.60f - i * 0.20f;
            float bottom = top - 0.19f;

            // Row bg
            var rowBG = new GameObject("MissionRow" + i, typeof(RectTransform), typeof(Image));
            rowBG.transform.SetParent(panelGO.transform, false);
            var rowRT = rowBG.GetComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0.02f, bottom + 0.01f);
            rowRT.anchorMax = new Vector2(0.98f, top - 0.01f);
            rowRT.offsetMin = rowRT.offsetMax = Vector2.zero;
            rowBG.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.20f);

            ui.missionTitles[i] = MakeLabel(rowBG.transform, "Title", "Mission",
                20, Color.white, new Vector2(0.02f, 0.50f), new Vector2(0.65f, 0.95f));

            ui.missionDescs[i] = MakeLabel(rowBG.transform, "Desc", "...",
                16, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.02f, 0.05f), new Vector2(0.65f, 0.52f));

            ui.missionProgress[i] = MakeLabel(rowBG.transform, "Progress", "0/1",
                18, gold, new Vector2(0.65f, 0.50f), new Vector2(0.98f, 0.95f));

            ui.missionClaim[i] = MakeButton(rowBG.transform, "ClaimBtn", "CLAIM",
                18, Color.white, green, new Vector2(0.65f, 0.05f), new Vector2(0.98f, 0.50f));

            ui.missionStatus[i] = ui.missionClaim[i].GetComponentInChildren<TMP_Text>();

            int captured = i;
            UnityEventTools.AddPersistentListener(ui.missionClaim[i].onClick, claimActions[captured]);
        }

        // Close button
        Button closeBtn = MakeButton(panelGO.transform, "CloseBtn", "CLOSE", 22,
            Color.white, btn, new Vector2(0.35f, 0.01f), new Vector2(0.65f, 0.08f));
        UnityEventTools.AddPersistentListener(closeBtn.onClick, ui.Close);

        // ── Daily button in menu ───────────────────────────────────
        AddMenuButton(canvas, ui, "DAILY");

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("Daily panel built. Save the scene.");
    }

    static void AddMenuButton(Canvas canvas, DailyUI ui, string label)
    {
        Transform btnGroup = FindButtonGroup(canvas);
        if (btnGroup == null)
        {
            Debug.LogWarning("Could not find ButtonGroup — place the DAILY button manually.");
            return;
        }

        float height = GetExistingButtonHeight(btnGroup);

        Color btnColor = new Color(0.15f, 0.17f, 0.24f, 1f);
        Color sky      = new Color(0.30f, 0.75f, 1.00f);
        Button btn = MakeMenuButton(btnGroup, "DailyBtn", label, sky, btnColor, height);
        UnityEventTools.AddPersistentListener(btn.onClick, ui.Open);
    }

    static Transform FindButtonGroup(Canvas canvas)
    {
        string[] paths = { "MainMenuPanel/ButtonGroup", "ButtonGroup", "MainMenuPanel" };
        foreach (string p in paths)
        {
            Transform t = canvas.transform.Find(p);
            if (t != null) return t;
        }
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
