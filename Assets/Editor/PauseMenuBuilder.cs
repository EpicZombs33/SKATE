using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the Game scene open: Tools > Add In-Game Pause Menu
/// Adds a MENU button (top-left) that opens a pause overlay with volume controls,
/// Resume, and Quit to Main Menu. Safe to re-run.
/// </summary>
public static class PauseMenuBuilder
{
    [MenuItem("Tools/Add In-Game Pause Menu")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the Game scene first."); return; }

        foreach (var old in Object.FindObjectsByType<PauseMenuUI>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old);
        DestroyByName("PausePanel");
        DestroyByName("PauseController");
        DestroyByName("PauseButton");

        // ── Panel ──
        GameObject panel = MakePanel("PausePanel", new Color(0.05f, 0.05f, 0.05f, 0.97f), canvas.transform);

        GameObject title = MakeLabel("PauseTitle", "PAUSED", 64, panel.transform);
        Place(title, 0f, 0.78f, 1f, 0.95f);

        GameObject controller = new GameObject("PauseController");
        PauseMenuUI ui = controller.AddComponent<PauseMenuUI>();
        ui.panel = panel;

        // ── Volume rows ──
        ui.musicValueLabel = VolumeRow(panel.transform, "MUSIC",    0.60f, ui, "MusicDown", "MusicUp");
        ui.sfxValueLabel   = VolumeRow(panel.transform, "SOUND FX", 0.49f, ui, "SfxDown",   "SfxUp");

        // ── Resume ──
        GameObject resumeBtn = MakeButton("ResumeButton", "RESUME", new Color(0.20f, 0.50f, 0.22f), panel.transform);
        RectTransform rbRT = resumeBtn.GetComponent<RectTransform>();
        rbRT.anchorMin = new Vector2(0.5f, 0.34f); rbRT.anchorMax = new Vector2(0.5f, 0.34f);
        rbRT.anchoredPosition = Vector2.zero; rbRT.sizeDelta = new Vector2(360, 76);
        AddClick(resumeBtn.GetComponent<Button>(), ui, "Resume");

        // ── Quit to menu ──
        GameObject quitBtn = MakeButton("QuitButton", "QUIT TO MENU", new Color(0.55f, 0.2f, 0.12f), panel.transform);
        RectTransform qbRT = quitBtn.GetComponent<RectTransform>();
        qbRT.anchorMin = new Vector2(0.5f, 0.22f); qbRT.anchorMax = new Vector2(0.5f, 0.22f);
        qbRT.anchoredPosition = Vector2.zero; qbRT.sizeDelta = new Vector2(360, 76);
        AddClick(quitBtn.GetComponent<Button>(), ui, "QuitToMenu");

        panel.SetActive(false);

        // ── MENU open button (top-left corner of the game) ──
        GameObject menuBtn = MakeButton("PauseButton", "MENU", new Color(0.25f, 0.25f, 0.25f), canvas.transform);
        RectTransform mbRT = menuBtn.GetComponent<RectTransform>();
        mbRT.anchorMin = new Vector2(0f, 1f); mbRT.anchorMax = new Vector2(0f, 1f);
        mbRT.pivot = new Vector2(0f, 1f); mbRT.anchoredPosition = new Vector2(24f, -24f);
        mbRT.sizeDelta = new Vector2(150f, 56f);
        ui.openButton = menuBtn;
        AddClick(menuBtn.GetComponent<Button>(), ui, "Open");

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        Debug.Log("In-game pause menu built (MENU button, top-left).");
        Selection.activeGameObject = controller;
    }

    static TMP_Text VolumeRow(Transform parent, string name, float y, PauseMenuUI ui, string down, string up)
    {
        GameObject row = new GameObject(name + "Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rRT = row.GetComponent<RectTransform>();
        rRT.anchorMin = new Vector2(0.5f, y); rRT.anchorMax = new Vector2(0.5f, y);
        rRT.pivot = new Vector2(0.5f, 0.5f); rRT.anchoredPosition = Vector2.zero;
        rRT.sizeDelta = new Vector2(720, 90);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16; hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        MakeRowLabel("Name", row.transform, name, 240, TextAlignmentOptions.MidlineLeft, 32);
        GameObject minus = MakeButton("Minus", "-", new Color(0.25f, 0.25f, 0.25f), row.transform);
        minus.GetComponent<RectTransform>().sizeDelta = new Vector2(72, 72);
        AddClick(minus.GetComponent<Button>(), ui, down);

        TMP_Text val = MakeRowLabel("Value", row.transform, "0%", 140, TextAlignmentOptions.Center, 34);

        GameObject plus = MakeButton("Plus", "+", new Color(0.25f, 0.25f, 0.25f), row.transform);
        plus.GetComponent<RectTransform>().sizeDelta = new Vector2(72, 72);
        AddClick(plus.GetComponent<Button>(), ui, up);

        return val;
    }

    // ── Helpers ──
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

    static TMP_Text MakeRowLabel(string name, Transform parent, string text, float width,
                                 TextAlignmentOptions align, int size)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = FontStyles.Bold; t.alignment = align; t.color = Color.white;
        g.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 80);
        return t;
    }

    static GameObject MakeButton(string name, string label, Color color, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = color;
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 64);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 30; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());
        return b;
    }

    static void Place(GameObject g, float xMin, float yMin, float xMax, float yMax)
    {
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(xMin, yMin); rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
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
