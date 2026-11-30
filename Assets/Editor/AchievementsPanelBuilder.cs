using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Builds the Achievements overlay (scrollable gallery + CLOSE button) and wires it
/// to a given "open" button. Used by:
///   • Tools > Add Achievements Panel        — MainMenu scene (uses the AchievementsButton)
///   • Tools > Add In-Game Achievements       — Game scene (GameAchievementsBuilder)
///
/// Safe to run more than once — it deletes any previous panel / controller and clears
/// the open button's old wiring first, so you never get duplicates or stale references.
/// </summary>
public static class AchievementsPanelBuilder
{
    [MenuItem("Tools/Add Achievements Panel")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the MainMenu scene first."); return; }

        Button achBtn = FindButtonByName("AchievementsButton");
        if (achBtn == null) { Debug.LogError("AchievementsButton not found in Hierarchy."); return; }

        BuildPanel(canvas, achBtn.gameObject);
    }

    /// <summary>
    /// Creates the achievements panel under <paramref name="canvas"/> and wires
    /// <paramref name="openButton"/> to open it. Saves the scene.
    /// </summary>
    public static void BuildPanel(Canvas canvas, GameObject openButton)
    {
        Button openBtn = openButton != null ? openButton.GetComponent<Button>() : null;

        // ── Clean up any previous run ──────────────────────────────
        foreach (var old in Object.FindObjectsByType<AchievementListUI>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old);                  // remove the script (panel or controller)
        DestroyByName(canvas.transform, "AchievementsPanel");
        DestroyByName(null, "AchievementsController");

        // Clear stale persistent OnClick listeners on the open button
        if (openBtn != null)
            for (int i = openBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(openBtn.onClick, i);

        // ── Build AchievementsPanel ────────────────────────────────
        GameObject panel = new GameObject("AchievementsPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.05f, 1f);   // fully opaque
        Stretch(panel.GetComponent<RectTransform>());

        // Header text
        GameObject header = new GameObject("HeaderText", typeof(RectTransform));
        header.transform.SetParent(panel.transform, false);
        TextMeshProUGUI hTMP = header.AddComponent<TextMeshProUGUI>();
        hTMP.text = "ACHIEVEMENTS";
        hTMP.fontSize = 60;
        hTMP.fontStyle = FontStyles.Bold;
        hTMP.alignment = TextAlignmentOptions.Center;
        hTMP.color = Color.white;
        RectTransform hRT = header.GetComponent<RectTransform>();
        hRT.anchorMin = new Vector2(0f, 0.88f);
        hRT.anchorMax = new Vector2(1f, 1f);
        hRT.offsetMin = hRT.offsetMax = Vector2.zero;

        // Unlocked counter
        GameObject counter = new GameObject("CounterText", typeof(RectTransform));
        counter.transform.SetParent(panel.transform, false);
        TextMeshProUGUI cTMP = counter.AddComponent<TextMeshProUGUI>();
        cTMP.text = "";
        cTMP.fontSize = 24;
        cTMP.alignment = TextAlignmentOptions.Center;
        cTMP.color = new Color(1f, 0.84f, 0.3f);
        RectTransform cRT = counter.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0.1f, 0.82f);
        cRT.anchorMax = new Vector2(0.9f, 0.89f);
        cRT.offsetMin = cRT.offsetMax = Vector2.zero;

        // ── Scroll View ───────────────────────────────────────────
        GameObject scrollGO = new GameObject("ScrollView", typeof(RectTransform));
        scrollGO.transform.SetParent(panel.transform, false);
        ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
        Image scrollBg = scrollGO.AddComponent<Image>();
        scrollBg.color = new Color(0f, 0f, 0f, 0.3f);
        RectTransform scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.05f, 0.12f);
        scrollRT.anchorMax = new Vector2(0.95f, 0.82f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        sr.horizontal = false;

        // Viewport — RectMask2D reliably clips rows to this rect.
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollGO.transform, false);
        viewport.AddComponent<RectMask2D>();
        RectTransform vpRT = viewport.GetComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero;
        vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        sr.viewport = vpRT;

        // Content
        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1);
        contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1f);
        contentRT.offsetMin = contentRT.offsetMax = Vector2.zero;
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 4;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;   // respect each row's LayoutElement height
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = contentRT;

        // ── Row prefab (disabled child of Content) ─────────────────
        GameObject rowPrefab = new GameObject("EntryPrefab", typeof(RectTransform));
        rowPrefab.transform.SetParent(content.transform, false);
        rowPrefab.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
        RectTransform rowRT = rowPrefab.GetComponent<RectTransform>();
        rowRT.sizeDelta = new Vector2(0, 70);
        LayoutElement rowLE = rowPrefab.AddComponent<LayoutElement>();
        rowLE.minHeight = 70;
        rowLE.preferredHeight = 70;
        HorizontalLayoutGroup hlg = rowPrefab.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(12, 12, 8, 8);
        hlg.spacing = 8;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        MakeRowText("Title",  rowPrefab.transform, 26, TextAlignmentOptions.MidlineLeft,  260f, FontStyles.Bold);
        MakeRowText("Desc",   rowPrefab.transform, 20, TextAlignmentOptions.MidlineLeft,  500f, FontStyles.Normal);
        MakeRowText("Status", rowPrefab.transform, 22, TextAlignmentOptions.MidlineRight, 160f, FontStyles.Bold);

        rowPrefab.SetActive(false);

        // ── Close button ───────────────────────────────────────────
        GameObject closeBtn = new GameObject("CloseButton", typeof(RectTransform));
        closeBtn.transform.SetParent(panel.transform, false);
        closeBtn.AddComponent<Image>().color = new Color(0.6f, 0.1f, 0.1f);
        closeBtn.AddComponent<Button>();
        RectTransform closeBtnRT = closeBtn.GetComponent<RectTransform>();
        closeBtnRT.anchorMin = new Vector2(0.5f, 0.02f);
        closeBtnRT.anchorMax = new Vector2(0.5f, 0.02f);
        closeBtnRT.anchoredPosition = Vector2.zero;
        closeBtnRT.sizeDelta = new Vector2(280, 65);

        GameObject closeLbl = new GameObject("Label", typeof(RectTransform));
        closeLbl.transform.SetParent(closeBtn.transform, false);
        TextMeshProUGUI clTMP = closeLbl.AddComponent<TextMeshProUGUI>();
        clTMP.text = "CLOSE";
        clTMP.fontSize = 30;
        clTMP.fontStyle = FontStyles.Bold;
        clTMP.alignment = TextAlignmentOptions.Center;
        clTMP.color = Color.white;
        Stretch(closeLbl.GetComponent<RectTransform>());

        // ── AchievementListUI on its OWN always-active controller ──
        GameObject controller = new GameObject("AchievementsController");
        AchievementListUI listUI = controller.AddComponent<AchievementListUI>();
        listUI.panel         = panel;
        listUI.contentParent = content.transform;
        listUI.entryPrefab   = rowPrefab;
        listUI.headerText    = cTMP;
        listUI.openButton    = openButton;

        panel.SetActive(false);

        // ── Wire buttons ───────────────────────────────────────────
        if (openBtn != null) AddClick(openBtn, listUI, "Open");
        AddClick(closeBtn.GetComponent<Button>(), listUI, "Close");

        // ── Mark dirty + SAVE ──────────────────────────────────────
        EditorUtility.SetDirty(listUI);
        if (openBtn != null) EditorUtility.SetDirty(openBtn);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("Achievements panel rebuilt, wired, and saved.");
        Selection.activeGameObject = controller;
    }

    static void AddClick(Button btn, MonoBehaviour target, string method)
    {
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(
            btn.onClick,
            (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction), target, method));
    }

    static void DestroyByName(Transform parent, string name)
    {
        if (parent != null)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) Object.DestroyImmediate(c.gameObject);
            }
        }
        else
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go != null && go.name == name) Object.DestroyImmediate(go);
        }
    }

    static void MakeRowText(string name, Transform parent, float size,
                            TextAlignmentOptions align, float width, FontStyles style)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        t.text = name;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = Color.white;
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, 0);
    }

    static Button FindButtonByName(string name)
    {
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (b.gameObject.name == name) return b;
        return null;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
