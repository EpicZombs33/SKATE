using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the MainMenu scene open: Tools > Add Settings Panel
/// Builds a Settings panel (music + SFX volume, reset progress) and a SETTINGS
/// button on the menu. Safe to re-run.
/// </summary>
public static class SettingsBuilder
{
    [MenuItem("Tools/Add Settings Panel")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the MainMenu scene first."); return; }

        foreach (var old in Object.FindObjectsByType<SettingsUI>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old);
        DestroyByName("SettingsPanel");
        DestroyByName("SettingsController");
        DestroyByName("SettingsButton");

        // ── Panel ──
        GameObject panel = MakePanel("SettingsPanel", new Color(0.05f, 0.05f, 0.05f, 1f), canvas.transform);

        GameObject title = MakeLabel("SettingsTitle", "SETTINGS", 60, panel.transform);
        Place(title, 0f, 0.86f, 1f, 1f);

        // Controller
        GameObject controller = new GameObject("SettingsController");
        SettingsUI ui = controller.AddComponent<SettingsUI>();
        ui.panel = panel;

        // ── Volume rows ──
        ui.musicValueLabel = VolumeRow(panel.transform, "MUSIC",    0.66f, ui, "MusicDown", "MusicUp");
        ui.sfxValueLabel   = VolumeRow(panel.transform, "SOUND FX", 0.54f, ui, "SfxDown",   "SfxUp");

        // ── Reset progress ──
        GameObject resetBtn = MakeButton("ResetButton", "RESET PROGRESS", new Color(0.55f, 0.2f, 0.1f), panel.transform);
        RectTransform rbRT = resetBtn.GetComponent<RectTransform>();
        rbRT.anchorMin = new Vector2(0.5f, 0.30f); rbRT.anchorMax = new Vector2(0.5f, 0.30f);
        rbRT.anchoredPosition = Vector2.zero; rbRT.sizeDelta = new Vector2(440, 72);
        ui.resetLabel = resetBtn.GetComponentInChildren<TMP_Text>();
        AddClick(resetBtn.GetComponent<Button>(), ui, "OnResetClicked");

        // ── Close ──
        GameObject closeBtn = MakeButton("SettingsCloseButton", "CLOSE", new Color(0.6f, 0.1f, 0.1f), panel.transform);
        RectTransform cbRT = closeBtn.GetComponent<RectTransform>();
        cbRT.anchorMin = new Vector2(0.5f, 0.10f); cbRT.anchorMax = new Vector2(0.5f, 0.10f);
        cbRT.anchoredPosition = Vector2.zero; cbRT.sizeDelta = new Vector2(280, 64);
        AddClick(closeBtn.GetComponent<Button>(), ui, "Close");

        panel.SetActive(false);

        // ── SETTINGS button (bottom-right corner of the menu) ──
        GameObject setBtn = MakeButton("SettingsButton", "SETTINGS",
            new Color(0.3f, 0.3f, 0.3f), canvas.transform);
        RectTransform sbRT = setBtn.GetComponent<RectTransform>();
        sbRT.anchorMin = new Vector2(1f, 0f); sbRT.anchorMax = new Vector2(1f, 0f);
        sbRT.pivot = new Vector2(1f, 0f); sbRT.anchoredPosition = new Vector2(-40f, 40f);
        sbRT.sizeDelta = new Vector2(320f, 72f);
        ui.openButton = setBtn;
        AddClick(setBtn.GetComponent<Button>(), ui, "Open");

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        Debug.Log("Settings panel built and wired.");
        Selection.activeGameObject = controller;
    }

    // Builds "NAME  [-]  value  [+]" centered at the given anchor Y. Returns the value label.
    static TMP_Text VolumeRow(Transform parent, string name, float y, SettingsUI ui, string downMethod, string upMethod)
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
        AddClick(minus.GetComponent<Button>(), ui, downMethod);

        TMP_Text val = MakeRowLabel("Value", row.transform, "0%", 140, TextAlignmentOptions.Center, 34);

        GameObject plus = MakeButton("Plus", "+", new Color(0.25f, 0.25f, 0.25f), row.transform);
        plus.GetComponent<RectTransform>().sizeDelta = new Vector2(72, 72);
        AddClick(plus.GetComponent<Button>(), ui, upMethod);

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
