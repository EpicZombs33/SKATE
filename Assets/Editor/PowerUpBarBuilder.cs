using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the Game scene open: Tools > Add Power-Up Bar
/// Builds a collapsible power-up menu in the bottom-right: a "POWER-UPS" toggle
/// button that folds/unfolds a grid of the 5 power-up buttons. Safe to re-run.
/// </summary>
public static class PowerUpBarBuilder
{
    [MenuItem("Tools/Add Power-Up Bar")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the Game scene first."); return; }

        foreach (var old in Object.FindObjectsByType<PowerUpManager>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        // ── Root container (bottom-right, invisible) ──
        GameObject bar = new GameObject("PowerUpBar", typeof(RectTransform));
        bar.transform.SetParent(canvas.transform, false);
        RectTransform barRT = bar.GetComponent<RectTransform>();
        barRT.anchorMin = new Vector2(1f, 0f);
        barRT.anchorMax = new Vector2(1f, 0f);
        barRT.pivot     = new Vector2(1f, 0f);
        barRT.anchoredPosition = new Vector2(-24f, 24f);
        barRT.sizeDelta = new Vector2(380f, 200f);

        PowerUpManager mgr = bar.AddComponent<PowerUpManager>();

        // ── Toggle button (always visible, bottom-right) ──
        GameObject toggle = MakeButton(bar.transform, "ToggleButton", "POWER-UPS  +",
                                       new Color(0.50f, 0.40f, 0.12f), 24, mgr, "Toggle");
        RectTransform tgRT = toggle.GetComponent<RectTransform>();
        tgRT.anchorMin = new Vector2(1f, 0f); tgRT.anchorMax = new Vector2(1f, 0f);
        tgRT.pivot = new Vector2(1f, 0f); tgRT.anchoredPosition = new Vector2(0f, 0f);
        tgRT.sizeDelta = new Vector2(200f, 56f);
        mgr.toggleLabel = toggle.GetComponentInChildren<TMP_Text>();

        // ── Panel (grid of 5, sits above the toggle) ──
        GameObject panel = new GameObject("PowerUpsPanel", typeof(RectTransform));
        panel.transform.SetParent(bar.transform, false);
        RectTransform pRT = panel.GetComponent<RectTransform>();
        pRT.anchorMin = new Vector2(1f, 0f); pRT.anchorMax = new Vector2(1f, 0f);
        pRT.pivot = new Vector2(1f, 0f); pRT.anchoredPosition = new Vector2(0f, 64f);
        pRT.sizeDelta = new Vector2(376f, 128f);

        GridLayoutGroup grid = panel.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(120f, 60f);
        grid.spacing  = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperLeft;

        mgr.drawLabel   = PowerButton(panel.transform, "DrawButton",   "DRAW",   new Color(0.20f, 0.60f, 0.30f), mgr, "UseExtraDraw");
        mgr.rerollLabel = PowerButton(panel.transform, "RerollButton", "REROLL", new Color(0.15f, 0.55f, 0.55f), mgr, "UseReroll");
        mgr.peekLabel   = PowerButton(panel.transform, "PeekButton",   "PEEK",   new Color(0.45f, 0.25f, 0.70f), mgr, "UsePeek");
        mgr.skipLabel   = PowerButton(panel.transform, "SkipButton",   "SKIP",   new Color(0.70f, 0.25f, 0.20f), mgr, "UseSkip");
        mgr.shieldLabel = PowerButton(panel.transform, "ShieldButton", "SHIELD", new Color(0.25f, 0.45f, 0.80f), mgr, "UseShield");

        mgr.powerUpsPanel = panel;

        EditorUtility.SetDirty(mgr);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("Collapsible Power-Up bar built (bottom-right). Click POWER-UPS to fold/unfold.");
        Selection.activeGameObject = bar;
    }

    // A power-up button whose label carries a live "xN" count line.
    static TMP_Text PowerButton(Transform parent, string name, string label, Color color,
                                PowerUpManager mgr, string method)
    {
        return MakeButton(parent, name, label + "\n<size=55%>x0</size>", color, 18, mgr, method)
               .GetComponentInChildren<TMP_Text>();
    }

    static GameObject MakeButton(Transform parent, string name, string labelText, Color color,
                                 int fontSize, PowerUpManager mgr, string method)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = color;
        Button btn = b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 60);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.richText = true;
        RectTransform tRT = t.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;

        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(
            btn.onClick,
            (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction), mgr, method));

        return b;
    }
}
