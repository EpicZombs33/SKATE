#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Game screen redesign, one small step per menu item. Open the Game scene first.
/// Every step is recorded with Undo (Ctrl+Z).
/// </summary>
public static class GameScreenRestyle
{
    const float PX = 8f;                 // canvas units per art pixel
    const float MULT = 1f / PX;          // pixelsPerUnitMultiplier for sliced pixel sprites
    const string UI = "Assets/Sprites/UI/";
    static readonly Color Slate = new Color(0.23f, 0.24f, 0.31f);

    // Step 1: MENU -> pause tile (top left), ACHIEVEMENTS -> medal tile (top right), both inside the safe area.
    [MenuItem("Tools/Game Screen - 1 Corner Buttons")]
    static void CornerButtons()
    {
        Transform safe = SafeArea();
        if (safe == null) return;
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite medal = Import("icon_medal_gold", Vector4.zero);

        Undo.SetCurrentGroupName("Game Screen - 1 Corner Buttons");
        int group = Undo.GetCurrentGroup();

        // pause (was the MENU button)
        GameObject pause = Find("PauseButton");
        if (pause != null)
        {
            Undo.SetTransformParent(pause.transform, safe, false, "Pause into safe area");
            Tile(pause, tile, new Vector2(0, 1), new Vector2(2 * PX, -2 * PX));
            foreach (var t in pause.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Pause label");
                t.text = "II";
                t.enableAutoSizing = false; t.fontSize = 56;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.color = Color.white;
                Stretch((RectTransform)t.transform);
            }
            Debug.Log("Corner Buttons: pause placed top left");
        }
        else Debug.LogWarning("Corner Buttons: couldn't find PauseButton");

        // medal (was the ACHIEVEMENTS button)
        GameObject ach = Find("InGameAchievementsButton");
        if (ach != null)
        {
            Undo.SetTransformParent(ach.transform, safe, false, "Achievements into safe area");
            Tile(ach, tile, new Vector2(1, 1), new Vector2(-2 * PX, -2 * PX));
            foreach (var t in ach.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t.gameObject, "Hide label");
                t.gameObject.SetActive(false);
            }
            Transform iconT = ach.transform.Find("Medal");
            if (iconT == null)
            {
                var g = new GameObject("Medal", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(g, "Medal");
                g.transform.SetParent(ach.transform, false);
                iconT = g.transform;
            }
            var img = iconT.GetComponent<Image>();
            img.sprite = medal; img.preserveAspect = true; img.raycastTarget = false; img.color = Color.white;
            var irt = (RectTransform)iconT;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(11 * PX, 13 * PX);
            irt.anchoredPosition = new Vector2(0, 0.5f * PX);
            Debug.Log("Corner Buttons: medal placed top right");
        }
        else Debug.LogWarning("Corner Buttons: couldn't find InGameAchievementsButton");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Corner Buttons done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 2: pause menu in the Settings style — orange frame inside the safe area, PAUSED title,
    // volume rows with -/+ and 10 gold bars, RESUME (green) and QUIT (red) skateboard buttons.
    [MenuItem("Tools/Game Screen - 2 Pause Menu")]
    static void PauseMenu()
    {
        PauseMenuUI ui = Object.FindObjectOfType<PauseMenuUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Pause Menu: no PauseMenuUI found — is the Game scene open?"); return; }
        Sprite tile  = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite card  = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Panels/panel_frame_a.png");
        Sprite deck  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_white.png");
        Sprite wheels= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_wheels.png");
        if (tile == null || card == null || frame == null || deck == null || wheels == null) { Debug.LogWarning("Pause Menu: missing sprites"); return; }

        Undo.SetCurrentGroupName("Game Screen - 2 Pause Menu");
        int group = Undo.GetCurrentGroup();
        Transform panel = ui.panel.transform;

        // dim the game behind, frame + contents go in a Safe child
        var pImg = panel.GetComponent<Image>();
        if (pImg == null) pImg = Undo.AddComponent<Image>(panel.gameObject);
        Undo.RecordObject(pImg, "Dim");
        pImg.sprite = null; pImg.color = new Color(0.04f, 0.045f, 0.06f, 0.88f); pImg.raycastTarget = true;
        var prt = (RectTransform)panel; Undo.RecordObject(prt, "Full screen");
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

        Transform safe = panel.Find("Safe");
        if (safe == null)
        {
            var g = new GameObject("Safe", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(g, "Safe");
            g.transform.SetParent(panel, false);
            safe = g.transform;
            Undo.AddComponent<SafeArea>(g);
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in panel) if (c != safe) kids.Add(c);
            foreach (var c in kids) Undo.SetTransformParent(c, safe, false, "Into Safe");
        }
        var srt = (RectTransform)safe;
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
        var sImg = safe.GetComponent<Image>();
        Undo.RecordObject(sImg, "Frame");
        sImg.sprite = frame; sImg.type = Image.Type.Sliced; sImg.pixelsPerUnitMultiplier = MULT; sImg.color = Color.white;

        // title
        TMP_Text titleText = null;
        Transform title = safe.Find("PauseTitle");
        if (title != null)
        {
            Mid(title.gameObject, 0, 48, 120, 14);
            titleText = title.GetComponent<TMP_Text>();
            if (titleText != null) { Undo.RecordObject(titleText, "Title"); titleText.text = "PAUSED"; Fixed(titleText, 64, TextAlignmentOptions.Center, Color.white); }
        }

        // volume rows
        Undo.RecordObject(ui, "Pause bars");
        ui.musicBars = VolumeRow(safe, "MUSICRow", 22, tile, card);
        ui.sfxBars   = VolumeRow(safe, "SOUND FXRow", 2, tile, card);

        // buttons
        Transform resume = safe.Find("ResumeButton");
        if (resume != null) DeckButton(resume.gameObject, deck, wheels, new Color(0.18f, 0.62f, 0.28f), -28, -24, "RESUME");
        Transform quit = safe.Find("QuitButton");
        if (quit != null) DeckButton(quit.gameObject, deck, wheels, new Color(0.72f, 0.16f, 0.16f), 28, -24, "QUIT");

        // note under the buttons
        Transform noteT = safe.Find("QuitNote");
        if (noteT == null)
        {
            var g = new GameObject("QuitNote", typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(g, "QuitNote");
            g.transform.SetParent(safe, false);
            noteT = g.transform;
        }
        Mid(noteT.gameObject, 0, -41, 120, 7);
        var note = noteT.GetComponent<TMP_Text>();
        if (titleText != null) note.font = titleText.font;
        note.text = "Quitting ends this game";
        Fixed(note, 30, TextAlignmentOptions.Center, new Color(0.78f, 0.8f, 0.86f));
        note.raycastTarget = false;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Pause Menu done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // One volume row (same as Settings): card bg, name, -, 10 bars, +, value. x/y in art pixels from the row's top-left.
    static Image[] VolumeRow(Transform parent, string rowName, float y, Sprite tile, Sprite card)
    {
        Transform row = parent.Find(rowName);
        if (row == null) { Debug.LogWarning("Pause Menu: couldn't find " + rowName); return null; }
        foreach (var lg in row.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
        var bg = row.GetComponent<Image>(); if (bg == null) bg = Undo.AddComponent<Image>(row.gameObject);
        Undo.RecordObject(bg, "Row bg");
        bg.sprite = card; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = MULT; bg.color = Color.white;
        Mid(row.gameObject, 0, y, 150, 18);

        Transform n = row.Find("Name");
        if (n != null) { In(n.gameObject, 7, 4, 45, 10); var t = n.GetComponent<TMP_Text>(); if (t != null) { Undo.RecordObject(t, "Name"); Fixed(t, 34, TextAlignmentOptions.MidlineLeft, Color.white); } }
        foreach (var (nm, x) in new[] { ("Minus", 55f), ("Plus", 121f) })
        {
            Transform b = row.Find(nm);
            if (b == null) continue;
            var bi = b.GetComponent<Image>();
            if (bi != null) { Undo.RecordObject(bi, nm); bi.sprite = tile; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = MULT; bi.color = Slate; }
            In(b.gameObject, x, 3, 11, 12);
            foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, nm + " label");
                Fixed(t, 40, TextAlignmentOptions.Center, Color.white);
                t.margin = new Vector4(0, 0, 0, 2 * PX);
                var trt = (RectTransform)t.transform; Undo.RecordObject(trt, "Label area");
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            }
        }
        Transform v = row.Find("Value");
        if (v != null) { In(v.gameObject, 134, 4, 14, 10); var t = v.GetComponent<TMP_Text>(); if (t != null) { Undo.RecordObject(t, "Value"); Fixed(t, 28, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f)); } }

        var bars = new Image[10];
        for (int k = 0; k < 10; k++)
        {
            Transform bt = row.Find("Bar" + k);
            GameObject bgo = bt != null ? bt.gameObject : null;
            if (bgo == null)
            {
                bgo = new GameObject("Bar" + k, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(bgo, "Bar");
                bgo.transform.SetParent(row, false);
            }
            var bi = bgo.GetComponent<Image>();
            bi.sprite = tile; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = MULT;
            bi.color = new Color(0.17f, 0.19f, 0.25f); bi.raycastTarget = false;
            In(bgo, 69 + k * 5, 4, 4, 10);
            bars[k] = bi;
        }
        return bars;
    }

    // Skateboard button: 400 x 152 units, wheels under the label, label centered on the board.
    static void DeckButton(GameObject go, Sprite deck, Sprite wheels, Color tint, float x, float y, string word)
    {
        Mid(go, x, y, 50, 19);
        var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(400, 152);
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
            Undo.RecordObject(t, "Deck label");
            t.text = word;
            Fixed(t, 34, TextAlignmentOptions.Center, Color.white);
            t.margin = Vector4.zero;
            var trt = (RectTransform)t.transform; Undo.RecordObject(trt, "Deck label area");
            trt.anchorMin = new Vector2(0, 0.36f); trt.anchorMax = new Vector2(1, 0.80f);
            trt.offsetMin = new Vector2(50, 0); trt.offsetMax = new Vector2(-50, 0);
        }
    }

    static void Fixed(TMP_Text t, float size, TextAlignmentOptions align, Color c)
    {
        t.enableAutoSizing = false; t.fontSize = size; t.alignment = align; t.color = c;
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }
    // centered on the screen: x, y, w, h in art pixels, y up = positive
    static void Mid(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, y * PX);
    }
    // inside a row: from the row's top-left, in art pixels
    static void In(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, -y * PX);
    }

    // Step 3: hook the AI name labels up so they show each AI's random nickname.
    [MenuItem("Tools/Game Screen - 3 AI Names")]
    static void AINameLabels()
    {
        LetterTrackerUI tracker = Object.FindObjectOfType<LetterTrackerUI>(true);
        if (tracker == null) { Debug.LogWarning("AI Names: no LetterTrackerUI found — is the Game scene open?"); return; }
        Undo.RecordObject(tracker, "AI name labels");
        tracker.aiNameTexts = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject label = Find("AI" + (i + 1) + "Label");
            if (label == null) { Debug.LogWarning("AI Names: couldn't find AI" + (i + 1) + "Label"); continue; }
            tracker.aiNameTexts[i] = label.GetComponent<TMP_Text>();
            Debug.Log("AI Names: AI" + (i + 1) + "Label hooked up");
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("AI Names done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── helpers ──────────────────────────────────────────────────
    static void Tile(GameObject go, Sprite tile, Vector2 corner, Vector2 pos)
    {
        var rt = (RectTransform)go.transform;
        Undo.RecordObject(rt, "Tile place");
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.sizeDelta = new Vector2(15 * PX, 15 * PX);
        rt.anchoredPosition = pos;
        var img = go.GetComponent<Image>();
        if (img == null) img = Undo.AddComponent<Image>(go);
        Undo.RecordObject(img, "Tile art");
        img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
        img.color = Slate; img.preserveAspect = false;
        var b = go.GetComponent<Button>();
        if (b != null)
        {
            Undo.RecordObject(b, "Tile tint");
            var cb = b.colors;
            cb.normalColor = Color.white; cb.selectedColor = Color.white;
            cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            b.colors = cb;
        }
    }

    static void Stretch(RectTransform rt)
    {
        Undo.RecordObject(rt, "Stretch");
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(0, 1 * PX); rt.offsetMax = Vector2.zero;   // up 1px to sit above the tile's shadow edge
    }

    static Transform SafeArea()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        Transform safe = canvas != null ? canvas.transform.Find("SafeArea") : null;
        if (safe == null) Debug.LogWarning("Game Screen: couldn't find Canvas/SafeArea — is the Game scene open?");
        return safe;
    }

    static Sprite Import(string name, Vector4 border)
    {
        string path = UI + name + ".png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Game Screen: missing " + path); return null; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.spriteBorder = border;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject Find(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }
}
#endif
