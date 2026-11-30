using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run once with the MainMenu scene OPEN: Tools > Add Difficulty Panel
///
/// Builds a difficulty chooser (EASY / MEDIUM / HARD + BACK) that appears when
/// PLAY is pressed, wires every button to MenuManager, and assigns the panel to
/// MenuManager.difficultyPanel. Requires the MainMenu scene (built by
/// MainMenuBuilder) to already exist in the open scene.
/// </summary>
public static class DifficultyPanelBuilder
{
    [MenuItem("Tools/Add Difficulty Panel")]
    public static void Build()
    {
        MenuManager mm = Object.FindFirstObjectByType<MenuManager>();
        if (mm == null)
        {
            EditorUtility.DisplayDialog("Add Difficulty Panel",
                "No MenuManager found in the open scene.\n\n" +
                "Open your MainMenu scene first, then run Tools > Add Difficulty Panel again.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Add Difficulty Panel",
                "No Canvas found in the open scene.", "OK");
            return;
        }

        if (mm.difficultyPanel != null)
        {
            if (!EditorUtility.DisplayDialog("Add Difficulty Panel",
                "MenuManager already has a difficultyPanel assigned. Build another one anyway?",
                "Build anyway", "Cancel"))
                return;
        }

        // ══ Panel (full-screen overlay) ══════════════════════════════
        GameObject panel = MakePanel("DifficultyPanel", new Color(0.05f, 0.05f, 0.05f, 0.97f), canvas.transform);

        // Title
        GameObject title = MakeLabel("DifficultyTitle", "SELECT DIFFICULTY", 72, panel.transform);
        RectTransform tRT = title.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0.5f, 0.78f);
        tRT.anchorMax = new Vector2(0.5f, 0.95f);
        tRT.anchoredPosition = Vector2.zero;
        tRT.sizeDelta = new Vector2(1000, 140);

        // ── Button column ────────────────────────────────────────────
        GameObject group = new GameObject("DifficultyButtons", typeof(RectTransform));
        group.transform.SetParent(panel.transform, false);
        RectTransform gRT = group.GetComponent<RectTransform>();
        gRT.anchorMin = new Vector2(0.5f, 0.22f);
        gRT.anchorMax = new Vector2(0.5f, 0.74f);
        gRT.anchoredPosition = Vector2.zero;
        gRT.sizeDelta = new Vector2(560, 0);

        VerticalLayoutGroup vlg = group.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 24;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = group.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject easyBtn = MakeButton("EasyButton",
            "EASY\n<size=20>AI plays loosely, rarely blocks</size>", group.transform);
        easyBtn.GetComponent<Image>().color = new Color(0.18f, 0.45f, 0.20f);

        GameObject medBtn = MakeButton("MediumButton",
            "MEDIUM\n<size=20>A balanced challenge</size>", group.transform);
        medBtn.GetComponent<Image>().color = new Color(0.52f, 0.42f, 0.12f);

        GameObject hardBtn = MakeButton("HardButton",
            "HARD\n<size=20>Smart, ruthless AI</size>", group.transform);
        hardBtn.GetComponent<Image>().color = new Color(0.55f, 0.16f, 0.16f);

        // ── Back button ──────────────────────────────────────────────
        GameObject backBtn = MakeButton("DifficultyBackButton", "BACK", panel.transform);
        RectTransform bRT = backBtn.GetComponent<RectTransform>();
        bRT.anchorMin = new Vector2(0.5f, 0.10f);
        bRT.anchorMax = new Vector2(0.5f, 0.10f);
        bRT.anchoredPosition = Vector2.zero;
        bRT.sizeDelta = new Vector2(300, 70);

        // ── Wire buttons ─────────────────────────────────────────────
        WireButton(easyBtn, mm, "PlayEasy");
        WireButton(medBtn,  mm, "PlayMedium");
        WireButton(hardBtn, mm, "PlayHard");
        WireButton(backBtn, mm, "CloseDifficulty");

        // ── Assign field + persist ───────────────────────────────────
        mm.difficultyPanel = panel;
        panel.SetActive(false);
        EditorUtility.SetDirty(mm);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("Difficulty panel built and wired. PLAY now opens difficulty selection.");
        Selection.activeGameObject = panel;
    }

    // ── Helpers (self-contained copies of MainMenuBuilder's) ─────────
    static GameObject MakePanel(string name, Color bg, Transform parent)
    {
        GameObject p = new GameObject(name, typeof(RectTransform));
        p.transform.SetParent(parent, false);
        Image img = p.AddComponent<Image>();
        img.color = bg;
        Stretch(p.GetComponent<RectTransform>());
        return p;
    }

    static GameObject MakeButton(string name, string label, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        Image img = b.AddComponent<Image>();
        img.color = new Color(0.15f, 0.15f, 0.15f);
        b.AddComponent<Button>();

        RectTransform rt = b.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(520, 96);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 36;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.richText = true;
        Stretch(t.GetComponent<RectTransform>());

        return b;
    }

    static GameObject MakeLabel(string name, string text, int size, Transform parent)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = g.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return g;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void WireButton(GameObject btnGO, MonoBehaviour target, string methodName)
    {
        if (target == null || methodName == null) return;
        Button btn = btnGO.GetComponent<Button>();
        UnityEngine.Events.UnityAction action =
            (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction), target, methodName);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, action);
    }
}
