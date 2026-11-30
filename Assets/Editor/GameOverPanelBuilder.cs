using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the Game scene open: Tools > Build GameOver Panel
///
/// Creates a GameOver overlay styled like the achievements panel (solid dark
/// background, big gold title), ensures a MenuManager exists, and wires the
/// PLAY AGAIN / MAIN MENU buttons. Safe to run more than once — it removes any
/// previous GameOverPanel first and saves the scene.
/// </summary>
public static class GameOverPanelBuilder
{
    [MenuItem("Tools/Build GameOver Panel")]
    public static void Build()
    {
        string sceneName = EditorSceneManager.GetActiveScene().name;
        if (sceneName != "Game")
        {
            Debug.LogError("Open the Game scene first! Current scene: " + sceneName);
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found in the Game scene."); return; }

        // ── Remove any previous panel (idempotent) ────────────────
        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            Transform c = canvas.transform.GetChild(i);
            if (c.name == "GameOverPanel") Object.DestroyImmediate(c.gameObject);
        }

        // ── GameOver Panel (solid dark, like the achievements panel) ──
        GameObject panel = new GameObject("GameOverPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.05f, 0.97f);
        Stretch(panel.GetComponent<RectTransform>());
        panel.SetActive(false);

        // Result text  (e.g. "YOU WIN!" or "AI 1 WINS!")
        GameObject resultGO = new GameObject("ResultText", typeof(RectTransform));
        resultGO.transform.SetParent(panel.transform, false);
        TextMeshProUGUI resultTMP = resultGO.AddComponent<TextMeshProUGUI>();
        resultTMP.text = "YOU WIN!";
        resultTMP.fontSize = 96;
        resultTMP.fontStyle = FontStyles.Bold;
        resultTMP.alignment = TextAlignmentOptions.Center;
        resultTMP.color = new Color(1f, 0.84f, 0.3f);   // gold
        RectTransform resultRT = resultGO.GetComponent<RectTransform>();
        resultRT.anchorMin = new Vector2(0.1f, 0.58f);
        resultRT.anchorMax = new Vector2(0.9f, 0.82f);
        resultRT.offsetMin = resultRT.offsetMax = Vector2.zero;

        // Subtitle ("GAME OVER")
        GameObject subGO = new GameObject("SubtitleText", typeof(RectTransform));
        subGO.transform.SetParent(panel.transform, false);
        TextMeshProUGUI subTMP = subGO.AddComponent<TextMeshProUGUI>();
        subTMP.text = "GAME OVER";
        subTMP.fontSize = 36;
        subTMP.fontStyle = FontStyles.Normal;
        subTMP.alignment = TextAlignmentOptions.Center;
        subTMP.color = new Color(1f, 1f, 1f, 0.7f);
        RectTransform subRT = subGO.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0.2f, 0.50f);
        subRT.anchorMax = new Vector2(0.8f, 0.60f);
        subRT.offsetMin = subRT.offsetMax = Vector2.zero;

        // Button row
        GameObject btnRow = new GameObject("ButtonRow", typeof(RectTransform));
        btnRow.transform.SetParent(panel.transform, false);
        RectTransform rowRT = btnRow.GetComponent<RectTransform>();
        rowRT.anchorMin = new Vector2(0.5f, 0.28f);
        rowRT.anchorMax = new Vector2(0.5f, 0.28f);
        rowRT.anchoredPosition = Vector2.zero;
        rowRT.sizeDelta = new Vector2(700, 90);
        HorizontalLayoutGroup hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 40;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth  = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        GameObject playAgainBtn = MakeButton("PlayAgainButton", "PLAY AGAIN", new Color(0.2f, 0.5f, 0.2f), btnRow.transform);
        GameObject mainMenuBtn  = MakeButton("MainMenuButton",  "MAIN MENU",  new Color(0.2f, 0.2f, 0.5f), btnRow.transform);

        // ── MenuManager (reuse if present, else create) ───────────
        MenuManager mm = Object.FindFirstObjectByType<MenuManager>();
        if (mm == null)
        {
            GameObject mmGO = new GameObject("MenuManager");
            mm = mmGO.AddComponent<MenuManager>();
        }
        mm.gameOverPanel = panel;
        mm.resultText    = resultTMP;
        // mainMenuPanel / creditsPanel / difficultyPanel stay null — not needed in this scene

        WireButton(playAgainBtn, mm, "PlayAgain");
        WireButton(mainMenuBtn,  mm, "BackToMenu");

        // ── Save ──────────────────────────────────────────────────
        EditorUtility.SetDirty(mm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("GameOver panel built, wired, and saved.");
        Selection.activeGameObject = panel;
    }

    // ── Helpers ───────────────────────────────────────────────────
    static GameObject MakeButton(string name, string label, Color color, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = color;
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 80);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 30;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());

        return b;
    }

    static void WireButton(GameObject btnGO, MonoBehaviour target, string methodName)
    {
        Button btn = btnGO.GetComponent<Button>();
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
        var action = (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
            typeof(UnityEngine.Events.UnityAction), target, methodName);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, action);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
