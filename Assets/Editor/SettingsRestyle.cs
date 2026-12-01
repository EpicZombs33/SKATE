#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Settings
/// Volume rows with chunky -/+ and a 10-bar meter, blue CREDITS tile, red RESET tile,
/// CLOSE above the rim. Everything is measured from the screen's top-center so it stays
/// centered on any phone. Recorded with Undo (Ctrl+Z).
/// </summary>
public static class SettingsRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/";

    [MenuItem("Tools/Restyle Settings")]
    static void Restyle()
    {
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        if (tile == null || card == null) { Debug.LogWarning("Restyle Settings: missing UI sprites"); return; }
        SettingsUI ui = Object.FindObjectOfType<SettingsUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Restyle Settings: no SettingsUI found"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Settings");
        int group = Undo.GetCurrentGroup();
        Undo.RecordObject(ui, "Settings style");

        Transform title = panel.Find("SettingsTitle");
        if (title != null)
        {
            var rt = (RectTransform)title; Undo.RecordObject(rt, "Title");
            rt.anchorMin = new Vector2(0.15f, 0.885f); rt.anchorMax = new Vector2(0.85f, 0.985f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        ui.musicBars = Row(panel, "MUSICRow", 29, tile, card);
        ui.sfxBars   = Row(panel, "SOUND FXRow", 9, tile, card);

        Transform credits = panel.Find("CreditsButton");
        if (credits == null)
        {
            // it may be sitting in a duplicate Settings panel — bring it into the real one
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.name == "CreditsButton" && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) { credits = t; break; }
            if (credits != null)
            {
                Undo.SetTransformParent(credits, panel, "Move Credits");
                Undo.RecordObject(credits.gameObject, "Show Credits");
                credits.gameObject.SetActive(true);
                Debug.Log("Restyle Settings: moved CreditsButton into the real Settings panel");
            }
        }
        if (credits != null)
        {
            Skin(credits.GetComponent<Image>(), tile, new Color(0.18f, 0.43f, 0.75f));
            Center(credits.gameObject, 0, -14, 70, 15);
            Label(credits, 16, 36);
            ClearWheels(credits);
        }
        Transform reset = panel.Find("ResetButton");
        if (reset != null)
        {
            Skin(reset.GetComponent<Image>(), tile, new Color(0.54f, 0.16f, 0.12f));
            Center(reset.gameObject, 0, -32, 70, 13);
            Label(reset, 12, 28);
        }

        Transform close = panel.Find("SettingsCloseButton");
        if (close != null)
        {
            var rt = (RectTransform)close; Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Settings done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Restyle Settings - Fix Credits Button")]
    static void FixCredits()
    {
        SettingsUI ui = Object.FindObjectOfType<SettingsUI>(true);
        MenuManager mm = Object.FindObjectOfType<MenuManager>(true);
        Transform credits = ui != null && ui.panel != null ? ui.panel.transform.Find("CreditsButton") : null;
        if (credits == null || mm == null) { Debug.LogWarning("Fix Credits: couldn't find CreditsButton or MenuManager"); return; }
        var btn = credits.GetComponent<Button>();
        Undo.RecordObject(btn, "Fix Credits");

        // clear every saved click action, then add the two we want
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, mm.OpenCredits);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, ui.Close);

        // make sure the credits screen draws on top of Settings
        if (mm.creditsPanel != null && ui.panel.transform.parent == mm.creditsPanel.transform.parent)
            Undo.SetSiblingIndex(mm.creditsPanel.transform, ui.panel.transform.GetSiblingIndex() + 1, "Credits on top");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Fix Credits done: CREDITS -> OpenCredits + close Settings. Press Ctrl+S to save.");
    }

    [MenuItem("Tools/Restyle Settings - Deck Buttons")]
    static void DeckButtons()
    {
        Sprite deck   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_white.png");
        Sprite wheels = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_wheels.png");
        SettingsUI ui = Object.FindObjectOfType<SettingsUI>(true);
        if (deck == null || wheels == null || ui == null || ui.panel == null) { Debug.LogWarning("Settings Deck Buttons: missing deck sprites or SettingsUI"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Settings - Deck Buttons");
        int group = Undo.GetCurrentGroup();

        Transform credits = panel.Find("CreditsButton");
        if (credits != null) Deck(credits.gameObject, deck, wheels, new Color(0.18f, 0.43f, 0.75f), -28, -22);
        Transform reset = panel.Find("ResetButton");
        if (reset != null) Deck(reset.gameObject, deck, wheels, new Color(0.45f, 0.12f, 0.10f), 28, -22);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Settings Deck Buttons done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Same deck as CLOSE: 400 x 152 units, 8 units per art pixel, wheels on top, label on the board.
    static void Deck(GameObject go, Sprite deck, Sprite wheels, Color tint, float x, float y)
    {
        var rt = (RectTransform)go.transform; Undo.RecordObject(rt, "Deck place");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(400, 152); rt.anchoredPosition = new Vector2(x * PX, y * PX);

        var img = go.GetComponent<Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Deck art");
            img.sprite = deck; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
            img.preserveAspect = false; img.color = tint;
        }
        var b = go.GetComponent<Button>();
        if (b != null)
        {
            Undo.RecordObject(b, "Deck tint");
            var cb = b.colors; cb.normalColor = Color.white; cb.selectedColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f); cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            b.colors = cb;
        }

        Transform wt = go.transform.Find("Wheels");
        GameObject w = wt != null ? wt.gameObject : null;
        if (w == null)
        {
            w = new GameObject("Wheels", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(w, "Wheels");
            w.transform.SetParent(go.transform, false);
        }
        w.transform.SetAsFirstSibling();
        var wrt = (RectTransform)w.transform;
        wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one; wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
        var wi = w.GetComponent<Image>();
        wi.sprite = wheels; wi.type = Image.Type.Sliced; wi.pixelsPerUnitMultiplier = MULT; wi.color = Color.white; wi.raycastTarget = false;

        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject == go) continue;
            Undo.RecordObject(t, "Deck label");
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 40;
            t.alignment = TextAlignmentOptions.Center; t.margin = Vector4.zero; t.color = Color.white;
            var trt = (RectTransform)t.transform; Undo.RecordObject(trt, "Deck label area");
            trt.anchorMin = new Vector2(0, 0.36f); trt.anchorMax = new Vector2(1, 0.80f);
            trt.offsetMin = new Vector2(70, 0); trt.offsetMax = new Vector2(-70, 0);
        }
    }

    // One volume row: card bg, name, -, 10 bars, +, value.  Positions are art pixels inside the row.
    static Image[] Row(Transform panel, string rowName, float y, Sprite tile, Sprite card)
    {
        Transform row = panel.Find(rowName);
        if (row == null) { Debug.LogWarning("Restyle Settings: couldn't find " + rowName); return null; }
        foreach (var lg in row.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
        var bg = row.GetComponent<Image>(); if (bg == null) bg = Undo.AddComponent<Image>(row.gameObject);
        Skin(bg, card, Color.white);
        Center(row.gameObject, 0, y, 150, 18);

        Transform n = row.Find("Name");
        if (n != null)
        {
            In(n.gameObject, 7, 4, 45, 10);
            var t = n.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "Name"); t.alignment = TextAlignmentOptions.MidlineLeft; t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 34; t.color = Color.white; }
        }
        Transform minus = row.Find("Minus"); if (minus != null) { Skin(minus.GetComponent<Image>(), tile, new Color(0.23f, 0.24f, 0.31f)); In(minus.gameObject, 55, 3, 11, 12); Label(minus, 18, 40); }
        Transform plus  = row.Find("Plus");  if (plus  != null) { Skin(plus.GetComponent<Image>(),  tile, new Color(0.23f, 0.24f, 0.31f)); In(plus.gameObject, 121, 3, 11, 12); Label(plus, 18, 40); }
        Transform v = row.Find("Value");
        if (v != null)
        {
            In(v.gameObject, 134, 4, 14, 10);
            var t = v.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "Value"); t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.95f, 0.76f, 0.2f); t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 28; }
        }

        var bars = new Image[10];
        for (int k = 0; k < 10; k++)
        {
            Transform bt = row.Find("Bar" + k);
            GameObject b = bt != null ? bt.gameObject : null;
            if (b == null)
            {
                b = new GameObject("Bar" + k, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(b, "Bar");
                b.transform.SetParent(row, false);
            }
            var bi = b.GetComponent<Image>();
            bi.sprite = tile; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = MULT;
            bi.color = new Color(0.17f, 0.19f, 0.25f); bi.raycastTarget = false;
            In(b, 69 + k * 5, 4, 4, 10);
            bars[k] = bi;
        }
        return bars;
    }

    // ── helpers ─────────────────────────────────────────────────
    static void Skin(Image img, Sprite s, Color c)
    {
        if (img == null) return;
        Undo.RecordObject(img, "Skin");
        img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT; img.color = c;
    }
    // centered on the screen: x and y are offsets from the middle (y up = positive)
    static void Center(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, y * PX);
    }
    // inside a row: from the row's top-left
    static void In(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, -y * PX);
    }
    static void Label(Transform btn, float min, float max)
    {
        foreach (var t in btn.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(t, "Label");
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max; t.alignment = TextAlignmentOptions.Center;
            t.margin = new Vector4(0, 0, 0, 2 * PX);
            var rt = (RectTransform)t.transform; Undo.RecordObject(rt, "Label area");
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
    static void ClearWheels(Transform btn)
    {
        Transform w = btn.Find("Wheels");
        if (w != null) Undo.DestroyObjectImmediate(w.gameObject);
    }
}
#endif
