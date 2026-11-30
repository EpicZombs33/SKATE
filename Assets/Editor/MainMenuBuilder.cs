using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run once: Tools > Build MainMenu Scene
/// Deletes itself after use — just delete the Editor folder when done.
/// </summary>
public static class MainMenuBuilder
{
    [MenuItem("Tools/Build MainMenu Scene")]
    public static void Build()
    {
        // ── Canvas ────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // EventSystem (only if one doesn't exist).
        // Use the new Input System UI module — StandaloneInputModule throws
        // "trying to read Input using UnityEngine.Input" under the new Input System.
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // ── MenuManager GameObject ────────────────────────────────
        GameObject mmGO = new GameObject("MenuManager");
        MenuManager mm = mmGO.AddComponent<MenuManager>();

        // ── Helper: full-screen panel ─────────────────────────────
        GameObject MakePanel(string name, Color bg, Transform parent)
        {
            GameObject p = new GameObject(name, typeof(RectTransform));
            p.transform.SetParent(parent, false);
            Image img = p.AddComponent<Image>();
            img.color = bg;
            Stretch(p.GetComponent<RectTransform>());
            return p;
        }

        // ── Helper: button ────────────────────────────────────────
        GameObject MakeButton(string name, string label, Transform parent)
        {
            GameObject b = new GameObject(name, typeof(RectTransform));
            b.transform.SetParent(parent, false);
            Image img = b.AddComponent<Image>();
            img.color = new Color(0.15f, 0.15f, 0.15f);
            b.AddComponent<Button>();

            RectTransform rt = b.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400, 80);

            GameObject t = new GameObject("Label", typeof(RectTransform));
            t.transform.SetParent(b.transform, false);
            TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 36;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            Stretch(t.GetComponent<RectTransform>());

            return b;
        }

        // ── Helper: TMP label ─────────────────────────────────────
        GameObject MakeLabel(string name, string text, int size, Transform parent)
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

        // ══ MAIN MENU PANEL ══════════════════════════════════════
        GameObject mainPanel = MakePanel("MainMenuPanel", new Color(0.05f, 0.05f, 0.05f, 1f), canvasGO.transform);

        // Title
        GameObject title = MakeLabel("TitleText", "SKATE", 120, mainPanel.transform);
        RectTransform titleRT = title.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 0.75f);
        titleRT.anchorMax = new Vector2(0.5f, 0.95f);
        titleRT.anchoredPosition = Vector2.zero;
        titleRT.sizeDelta = new Vector2(600, 200);

        // Subtitle
        GameObject sub = MakeLabel("SubtitleText", "THE CARD GAME", 28, mainPanel.transform);
        RectTransform subRT = sub.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0.5f, 0.67f);
        subRT.anchorMax = new Vector2(0.5f, 0.76f);
        subRT.anchoredPosition = Vector2.zero;
        subRT.sizeDelta = new Vector2(400, 60);
        sub.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Normal;

        // Button column
        GameObject btnGroup = new GameObject("ButtonGroup", typeof(RectTransform));
        btnGroup.transform.SetParent(mainPanel.transform, false);
        RectTransform bgRT = btnGroup.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0.5f, 0.2f);
        bgRT.anchorMax = new Vector2(0.5f, 0.65f);
        bgRT.anchoredPosition = Vector2.zero;
        bgRT.sizeDelta = new Vector2(420, 0);
        VerticalLayoutGroup vlg = btnGroup.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = btnGroup.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject playBtn   = MakeButton("PlayButton",         "PLAY",         btnGroup.transform);
        GameObject achBtn    = MakeButton("AchievementsButton", "ACHIEVEMENTS", btnGroup.transform);
        GameObject credBtn   = MakeButton("CreditsButton",      "CREDITS",      btnGroup.transform);
        GameObject quitBtn   = MakeButton("QuitButton",         "QUIT",         btnGroup.transform);

        // Wire Play button colour to stand out
        playBtn.GetComponent<Image>().color = new Color(0.2f, 0.5f, 0.2f);

        // ══ CREDITS PANEL ════════════════════════════════════════
        GameObject credPanel = MakePanel("CreditsPanel", new Color(0.05f, 0.05f, 0.05f, 0.97f), canvasGO.transform);
        credPanel.SetActive(false);

        GameObject credTitle = MakeLabel("CreditsTitle", "CREDITS", 72, credPanel.transform);
        RectTransform ctRT = credTitle.GetComponent<RectTransform>();
        ctRT.anchorMin = new Vector2(0.5f, 0.8f);
        ctRT.anchorMax = new Vector2(0.5f, 0.95f);
        ctRT.anchoredPosition = Vector2.zero;
        ctRT.sizeDelta = new Vector2(600, 120);

        GameObject credText = MakeLabel("CreditsText",
            "Design & Development\n[Your Name]\n\nFull Sail University\n2026",
            28, credPanel.transform);
        credText.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Normal;
        RectTransform credTxtRT = credText.GetComponent<RectTransform>();
        credTxtRT.anchorMin = new Vector2(0.2f, 0.35f);
        credTxtRT.anchorMax = new Vector2(0.8f, 0.78f);
        credTxtRT.anchoredPosition = Vector2.zero;
        credTxtRT.sizeDelta = Vector2.zero;

        GameObject backBtn = MakeButton("BackButton", "BACK", credPanel.transform);
        RectTransform backRT = backBtn.GetComponent<RectTransform>();
        backRT.anchorMin = new Vector2(0.5f, 0.12f);
        backRT.anchorMax = new Vector2(0.5f, 0.12f);
        backRT.anchoredPosition = Vector2.zero;
        backRT.sizeDelta = new Vector2(300, 70);

        // ── Wire MenuManager fields ────────────────────────────────
        mm.mainMenuPanel = mainPanel;
        mm.creditsPanel  = credPanel;
        // gameOverPanel stays null (not needed in this scene)

        // ── Wire button OnClick events ─────────────────────────────
        WireButton(playBtn,  mm, "PlayGame");
        WireButton(achBtn,   null, null);   // user wires AchievementListUI manually
        WireButton(credBtn,  mm, "OpenCredits");
        WireButton(quitBtn,  mm, "QuitGame");
        WireButton(backBtn,  mm, "CloseCredits");

        // ── Mark scene dirty and save ──────────────────────────────
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("MainMenu scene built! Wire the Achievements button to AchievementListUI.Open manually.");
        Selection.activeGameObject = mmGO;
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
