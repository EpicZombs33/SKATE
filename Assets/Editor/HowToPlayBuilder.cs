using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the MainMenu scene open: Tools > Add How To Play
/// Builds a scrollable rules panel + a HOW TO PLAY button on the menu. Safe to re-run.
/// </summary>
public static class HowToPlayBuilder
{
    const string Rules =
"<b>GOAL</b>\n" +
"Be the last skater rolling. Spell <b>S-K-A-T-E</b> and you're out!\n\n" +
"<b>YOUR TURN</b>\n" +
"Drag a card onto the discard pile to play it, or tap TAKE LETTER.\n" +
"If a trick is active, match it (or play a Wildcard) — otherwise take a letter.\n" +
"Draw back up to 5 cards, then press END TURN.\n\n" +
"<b>TRICK CARDS</b>\n" +
"Ollie, Kickflip, grinds, etc. The next players must play the SAME trick or take a letter.\n" +
"<b>Wildcard</b> — lead it and you call the trick everyone must match.\nPlayed against a trick, it matches anything.\n\n" +
"<b>OBSTACLES</b> (each hits the next player differently)\n" +
"<b>Work Zone</b> — they're blocked: can only play a Special or pass.\n" +
"<b>Police</b> — blocked; counter it with Break the Law.\n" +
"<b>Gravel</b> — they wipe out and take a letter.\n" +
"<b>Granny Crossing</b> — they lose their whole turn.\n" +
"<b>Grocery Cart</b> — blocks the next TWO players.\n\n" +
"<b>RECOVERY</b>\n" +
"Removes one of your letters — needs the matching trick card in your hand.\n\n" +
"<b>SPECIAL CARDS</b>\n" +
"You're dealt 2 at the start (3 in a 1v1). They don't count toward your 5 and never refill.\n" +
"<b>Safe Card</b> — cancel an active trick.   <b>Break the Law</b> — beat a Police block.\n" +
"<b>Recover 3</b> — remove 3 letters.   <b>Swap</b> — trade hands with a random opponent.\n\n" +
"<b>LETTERS</b>\n" +
"Miss a trick = take a letter. Collect all five (S-K-A-T-E) and you're eliminated.\n\n" +
"<b>WIN & EARN</b>\n" +
"Outlast everyone to win. Place well to earn <b>Skate Tokens</b>, then spend them in the SHOP on " +
"card backs, table themes, skater colors, and power-ups (Extra Draw, Shield, Skip, Peek, Reroll)!";

    [MenuItem("Tools/Add How To Play")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the MainMenu scene first."); return; }

        DestroyByName("HowToPlayPanel");
        DestroyByName("HowToPlayButton");

        // ── Panel ──
        GameObject panel = MakePanel("HowToPlayPanel", new Color(0.05f, 0.05f, 0.05f, 1f), canvas.transform);

        GameObject title = MakeLabel("HtpTitle", "HOW TO PLAY", 60, panel.transform);
        Place(title, 0f, 0.88f, 1f, 1f);

        // ── Scroll view ──
        GameObject scrollGO = new GameObject("ScrollView", typeof(RectTransform));
        scrollGO.transform.SetParent(panel.transform, false);
        ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
        scrollGO.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);
        RectTransform scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.08f, 0.13f); scrollRT.anchorMax = new Vector2(0.92f, 0.86f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        sr.horizontal = false;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollGO.transform, false);
        viewport.AddComponent<RectMask2D>();
        RectTransform vpRT = viewport.GetComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = new Vector2(16, 16); vpRT.offsetMax = new Vector2(-16, -16);
        sr.viewport = vpRT;

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        TextMeshProUGUI body = content.AddComponent<TextMeshProUGUI>();
        body.text = Rules;
        body.fontSize = 28;
        body.color = Color.white;
        body.richText = true;
        body.alignment = TextAlignmentOptions.TopLeft;
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1); contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1f);
        contentRT.offsetMin = contentRT.offsetMax = Vector2.zero;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = contentRT;

        // ── Close button (just hides the panel) ──
        GameObject closeBtn = MakeButton("HtpCloseButton", "CLOSE", new Color(0.6f, 0.1f, 0.1f), panel.transform);
        RectTransform cbRT = closeBtn.GetComponent<RectTransform>();
        cbRT.anchorMin = new Vector2(0.5f, 0.03f); cbRT.anchorMax = new Vector2(0.5f, 0.03f);
        cbRT.anchoredPosition = Vector2.zero; cbRT.sizeDelta = new Vector2(280, 64);

        panel.SetActive(false);

        // ── HOW TO PLAY button (bottom-left corner of the menu) ──
        GameObject htpBtn = MakeButton("HowToPlayButton", "HOW TO PLAY",
            new Color(0.2f, 0.35f, 0.5f), canvas.transform);
        RectTransform hbRT = htpBtn.GetComponent<RectTransform>();
        hbRT.anchorMin = new Vector2(0f, 0f); hbRT.anchorMax = new Vector2(0f, 0f);
        hbRT.pivot = new Vector2(0f, 0f); hbRT.anchoredPosition = new Vector2(40f, 40f);
        hbRT.sizeDelta = new Vector2(320f, 72f);

        // Wire (no controller needed — just toggle the panel active)
        SetActiveOnClick(htpBtn.GetComponent<Button>(), panel, true);
        SetActiveOnClick(closeBtn.GetComponent<Button>(), panel, false);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        Debug.Log("How To Play panel built and wired.");
        Selection.activeGameObject = panel;
    }

    // ── Helpers ──
    static void SetActiveOnClick(Button btn, GameObject target, bool value)
    {
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
        UnityEngine.Events.UnityAction<bool> call =
            (UnityEngine.Events.UnityAction<bool>)System.Delegate.CreateDelegate(
                typeof(UnityEngine.Events.UnityAction<bool>), target, "SetActive");
        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(btn.onClick, call, value);
    }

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
