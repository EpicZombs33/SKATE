using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Run with the MainMenu scene open: Tools > Add Token Store
/// Builds the demo "Get Skate Tokens" panel + a GET TOKENS button on the menu.
/// Safe to re-run.
/// </summary>
public static class TokenStoreBuilder
{
    [MenuItem("Tools/Add Token Store")]
    public static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas found. Open the MainMenu scene first."); return; }

        // Cleanup
        foreach (var old in Object.FindObjectsByType<TokenStoreUI>(FindObjectsSortMode.None))
            Object.DestroyImmediate(old);
        DestroyByName("TokenStorePanel");
        DestroyByName("TokenStoreController");
        DestroyByName("GetTokensButton");

        // ══ Panel ══
        GameObject panel = MakePanel("TokenStorePanel", new Color(0.05f, 0.05f, 0.05f, 1f), canvas.transform);

        GameObject title = MakeLabel("TokenTitle", "GET " + Economy.TokenName.ToUpper(), 64, panel.transform);
        Place(title, 0f, 0.86f, 1f, 1f);

        GameObject sub = MakeLabel("TokenSubtitle", "Demo store — tokens granted instantly (no real charge)", 24, panel.transform);
        sub.GetComponent<TextMeshProUGUI>().color = new Color(1f, 1f, 1f, 0.6f);
        sub.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Italic;
        Place(sub, 0.1f, 0.80f, 0.9f, 0.86f);

        GameObject bal = MakeLabel("TokenBalance", "Balance: 0 " + Economy.TokenName, 26, panel.transform);
        bal.GetComponent<TextMeshProUGUI>().color = new Color(1f, 0.84f, 0.3f);
        Place(bal, 0.1f, 0.74f, 0.9f, 0.80f);

        // ── Content (vertical column of pack rows, centered) ──
        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(panel.transform, false);
        RectTransform contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0.5f, 0.5f);
        contentRT.anchorMax = new Vector2(0.5f, 0.5f);
        contentRT.pivot = new Vector2(0.5f, 0.5f);
        contentRT.anchoredPosition = new Vector2(0f, -10f);
        contentRT.sizeDelta = new Vector2(960f, 560f);
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 16;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false; vlg.childForceExpandWidth = false;
        vlg.childControlHeight = false; vlg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ── Row template ──
        GameObject row = new GameObject("EntryPrefab", typeof(RectTransform));
        row.transform.SetParent(content.transform, false);
        row.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(900, 100);
        LayoutElement rowLE = row.AddComponent<LayoutElement>();
        rowLE.minHeight = 100; rowLE.preferredHeight = 100;
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(24, 24, 10, 10); hlg.spacing = 16;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        MakeRowText("Amount", row.transform, 34, TextAlignmentOptions.MidlineLeft,  440f, FontStyles.Bold,   Color.white);
        MakeRowText("Bonus",  row.transform, 24, TextAlignmentOptions.MidlineLeft,  240f, FontStyles.Bold,   new Color(1f, 0.84f, 0.3f));
        MakeBuyButton("BuyButton", row.transform);
        row.SetActive(false);

        // ── Close ──
        GameObject closeBtn = MakeButton("TokenCloseButton", "CLOSE", new Color(0.6f, 0.1f, 0.1f), panel.transform);
        RectTransform cbRT = closeBtn.GetComponent<RectTransform>();
        cbRT.anchorMin = new Vector2(0.5f, 0.04f); cbRT.anchorMax = new Vector2(0.5f, 0.04f);
        cbRT.anchoredPosition = Vector2.zero; cbRT.sizeDelta = new Vector2(280, 65);

        panel.SetActive(false);

        // ── Controller ──
        GameObject controller = new GameObject("TokenStoreController");
        TokenStoreUI store = controller.AddComponent<TokenStoreUI>();
        store.panel         = panel;
        store.contentParent = content.transform;
        store.entryPrefab   = row;
        store.balanceText   = bal.GetComponent<TextMeshProUGUI>();

        // ── GET TOKENS button on the menu (top-left, under the balance label) ──
        GameObject getBtn = MakeButton("GetTokensButton", "GET TOKENS", new Color(0.18f, 0.45f, 0.20f), canvas.transform);
        RectTransform gbRT = getBtn.GetComponent<RectTransform>();
        gbRT.anchorMin = new Vector2(0f, 1f); gbRT.anchorMax = new Vector2(0f, 1f);
        gbRT.pivot = new Vector2(0f, 1f); gbRT.anchoredPosition = new Vector2(40f, -96f);
        gbRT.sizeDelta = new Vector2(240f, 56f);
        store.openButton = getBtn;

        AddClick(getBtn.GetComponent<Button>(), store, "Open");
        AddClick(closeBtn.GetComponent<Button>(), store, "Close");

        EditorUtility.SetDirty(store);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("Token store built. GET TOKENS button added to the menu (demo — grants instantly).");
        Selection.activeGameObject = controller;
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

    static void Place(GameObject g, float xMin, float yMin, float xMax, float yMax)
    {
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static GameObject MakeButton(string name, string label, Color color, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = color;
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 65);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.fontSize = 30; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());
        return b;
    }

    static void MakeBuyButton(string name, Transform parent)
    {
        GameObject b = new GameObject(name, typeof(RectTransform));
        b.transform.SetParent(parent, false);
        b.AddComponent<Image>().color = new Color(0.20f, 0.55f, 0.25f);
        b.AddComponent<Button>();
        b.GetComponent<RectTransform>().sizeDelta = new Vector2(180, 72);

        GameObject t = new GameObject("Label", typeof(RectTransform));
        t.transform.SetParent(b.transform, false);
        TextMeshProUGUI tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = "$0.99"; tmp.fontSize = 28; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        Stretch(t.GetComponent<RectTransform>());
    }

    static void MakeRowText(string name, Transform parent, float size,
                            TextAlignmentOptions align, float width, FontStyles style, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        t.text = name; t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = color;
        g.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 80);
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
