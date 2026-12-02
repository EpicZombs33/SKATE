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
            if (word != null) t.text = word;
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

    // Step 4: the three AI seats — round avatar, cards fanned behind it, red card-count bubble,
    // dark plates for the name and letters. Top seat centered; left and right seats mirror each other.
    [MenuItem("Tools/Game Screen - 4 AI Seats")]
    static void AISeats()
    {
        LetterTrackerUI tracker = Object.FindObjectOfType<LetterTrackerUI>(true);
        AIHandUI hands = Object.FindObjectOfType<AIHandUI>(true);
        if (tracker == null || hands == null) { Debug.LogWarning("AI Seats: need LetterTrackerUI and AIHandUI — is the Game scene open?"); return; }
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite disc = Import("seat_disc", Vector4.zero);
        Sprite mask = Import("seat_face_mask", Vector4.zero);
        Sprite bubble = Import("seat_bubble", Vector4.zero);
        var avatars = new Sprite[AINames.Avatars.Length];
        for (int i = 0; i < avatars.Length; i++) avatars[i] = ImportAt("Assets/Sprites/Avatars/avatar_" + AINames.Avatars[i] + ".png");
        if (tile == null || disc == null || mask == null || bubble == null) return;

        Undo.SetCurrentGroupName("Game Screen - 4 AI Seats");
        int group = Undo.GetCurrentGroup();
        Undo.RecordObject(tracker, "Seats");
        Undo.RecordObject(hands, "Seats");
        tracker.avatarSprites = avatars;
        tracker.aiAvatarImages = new Image[3];
        hands.countTexts = new TMP_Text[3];
        hands.fanMode = true;
        hands.fanCardSize = new Vector2(12 * PX, 17 * PX);

        for (int i = 0; i < 3; i++)
        {
            int n = i + 1;
            GameObject panel = Find("AI" + n + "Panel");
            if (panel == null) { Debug.LogWarning("AI Seats: couldn't find AI" + n + "Panel"); continue; }
            foreach (var lg in panel.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
            foreach (var f in panel.GetComponents<ContentSizeFitter>()) Undo.DestroyObjectImmediate(f);
            var pImg = panel.GetComponent<Image>();
            if (pImg != null) { Undo.RecordObject(pImg, "Clear panel"); pImg.color = new Color(0, 0, 0, 0); pImg.raycastTarget = false; }

            var prt = (RectTransform)panel.transform;
            Undo.RecordObject(prt, "Seat place");
            bool top = n == 1, left = n == 2;
            if (top) { prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 1); prt.sizeDelta = new Vector2(112 * PX, 24 * PX); prt.anchoredPosition = new Vector2(0, -1 * PX); }
            else
            {
                Vector2 a = left ? new Vector2(0, 0.5f) : new Vector2(1, 0.5f);
                prt.anchorMin = prt.anchorMax = prt.pivot = a;
                prt.sizeDelta = new Vector2(42 * PX, 40 * PX);
                prt.anchoredPosition = new Vector2((left ? 1 : -1) * PX, 13.5f * PX);
            }
            Vector2 ring = top ? Vector2.zero : new Vector2(0, 8);   // avatar center, art px from panel center

            // cards fanned behind the avatar
            GameObject area = Find("CardArea" + n);
            if (area != null)
            {
                foreach (var lg in area.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
                foreach (var f in area.GetComponents<ContentSizeFitter>()) Undo.DestroyObjectImmediate(f);
                var aImg = area.GetComponent<Image>();
                if (aImg != null) { Undo.RecordObject(aImg, "Clear area"); aImg.color = new Color(0, 0, 0, 0); aImg.raycastTarget = false; }
                if (area.transform.parent != panel.transform) Undo.SetTransformParent(area.transform, panel.transform, false, "Area into seat");
                At(area, ring, new Vector2(22, 22));
                Undo.SetSiblingIndex(area.transform, 0, "Cards behind");
            }

            // avatar: ring -> round mask -> face
            GameObject ringGo = Child(panel.transform, "Ring", typeof(Image));
            At(ringGo, ring, new Vector2(22, 22));
            var ri = ringGo.GetComponent<Image>(); ri.sprite = disc; ri.color = new Color(0.23f, 0.24f, 0.32f); ri.raycastTarget = false;
            GameObject maskGo = Child(ringGo.transform, "FaceMask", typeof(Image), typeof(Mask));
            At(maskGo, Vector2.zero, new Vector2(18, 18));
            var mi = maskGo.GetComponent<Image>(); mi.sprite = mask; mi.color = Color.white; mi.raycastTarget = false;
            maskGo.GetComponent<Mask>().showMaskGraphic = false;
            GameObject face = Child(maskGo.transform, "Face", typeof(Image));
            At(face, Vector2.zero, new Vector2(18, 18));
            var fi = face.GetComponent<Image>(); fi.sprite = avatars[0]; fi.color = Color.white; fi.raycastTarget = false;
            tracker.aiAvatarImages[i] = fi;

            // red card-count bubble
            GameObject bub = Child(panel.transform, "CountBubble", typeof(Image));
            At(bub, ring + new Vector2(9.5f, -8.5f), new Vector2(9, 9));
            var bi = bub.GetComponent<Image>(); bi.sprite = bubble; bi.color = new Color(0.89f, 0.23f, 0.31f); bi.raycastTarget = false;
            GameObject cnt = Child(bub.transform, "Count", typeof(TextMeshProUGUI));
            var crt = (RectTransform)cnt.transform; crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var ct = cnt.GetComponent<TMP_Text>(); ct.text = "5"; Fixed(ct, 26, TextAlignmentOptions.Center, Color.white); ct.fontStyle = FontStyles.Bold; ct.raycastTarget = false;
            hands.countTexts[i] = ct;

            // plates
            GameObject label = Find("AI" + n + "Label");
            GameObject letters = Find("AI" + n + "ScoreText");
            if (label != null) { var lt = label.GetComponent<TMP_Text>(); if (lt != null) { Undo.RecordObject(lt, "Name"); Fixed(lt, 26, TextAlignmentOptions.Center, Color.white); ct.font = lt.font; } }
            if (letters != null) { var st = letters.GetComponent<TMP_Text>(); if (st != null) { Undo.RecordObject(st, "Letters"); Fixed(st, 26, TextAlignmentOptions.Center, Color.white); st.richText = true; } }
            if (top)
            {
                GameObject np = Plate(panel.transform, "NamePlate", tile, new Vector2(-36, 0), new Vector2(40, 11));
                GameObject lp = Plate(panel.transform, "LettersPlate", tile, new Vector2(36, 0), new Vector2(40, 11));
                if (label != null) { Undo.SetTransformParent(label.transform, np.transform, false, "Name into plate"); Fill(label, 0, 0); }
                if (letters != null) { Undo.SetTransformParent(letters.transform, lp.transform, false, "Letters into plate"); Fill(letters, 0, 0); }
            }
            else
            {
                GameObject pl = Plate(panel.transform, "Plate", tile, new Vector2(0, -12.5f), new Vector2(40, 13));
                if (label != null) { Undo.SetTransformParent(label.transform, pl.transform, false, "Name into plate"); Half(label, true); }
                if (letters != null) { Undo.SetTransformParent(letters.transform, pl.transform, false, "Letters into plate"); Half(letters, false); }
            }
            Undo.SetSiblingIndex(bub.transform, panel.transform.childCount - 1, "Bubble on top");
            Debug.Log("AI Seats: AI" + n + " seat done");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("AI Seats done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static GameObject Child(Transform parent, string name, params System.Type[] comps)
    {
        Transform t = parent.Find(name);
        if (t != null) return t.gameObject;
        var types = new System.Collections.Generic.List<System.Type> { typeof(RectTransform) };
        types.AddRange(comps);
        var g = new GameObject(name, types.ToArray());
        Undo.RegisterCreatedObjectUndo(g, name);
        g.transform.SetParent(parent, false);
        return g;
    }
    // center-anchored at an offset from the parent's center (art pixels, y up)
    static void At(GameObject g, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one;
        rt.sizeDelta = size * PX; rt.anchoredPosition = pos * PX;
    }
    static GameObject Plate(Transform parent, string name, Sprite tile, Vector2 pos, Vector2 size)
    {
        GameObject p = Child(parent, name, typeof(Image));
        At(p, pos, size);
        var img = p.GetComponent<Image>();
        img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
        img.color = new Color(0.10f, 0.11f, 0.18f); img.raycastTarget = false;
        return p;
    }
    static void Fill(GameObject g, float bottom, float top)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Fill");
        rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(0, bottom * PX + 1 * PX); rt.offsetMax = new Vector2(0, -top * PX);   // +1px: above the plate's shadow edge
    }
    static void Half(GameObject g, bool upper)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Half");
        rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one;
        rt.anchorMin = new Vector2(0, upper ? 0.5f : 0f); rt.anchorMax = new Vector2(1, upper ? 1f : 0.5f);
        rt.offsetMin = new Vector2(0, upper ? 0 : 1 * PX); rt.offsetMax = new Vector2(0, upper ? -1 * PX : 0);
    }
    static Sprite ImportAt(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Game Screen: missing " + path); return null; }
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Step 4b: AI nicknames a bit bigger (26 -> 32).
    [MenuItem("Tools/Game Screen - 4b Bigger AI Names")]
    static void BiggerNames()
    {
        for (int n = 1; n <= 3; n++)
        {
            GameObject label = Find("AI" + n + "Label");
            var t = label != null ? label.GetComponent<TMP_Text>() : null;
            if (t == null) { Debug.LogWarning("Bigger Names: couldn't find AI" + n + "Label"); continue; }
            Undo.RecordObject(t, "Bigger name");
            t.enableAutoSizing = false; t.fontSize = 32;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Bigger AI Names done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 5: draw + discard piles — no dark boxes, real card-size piles side by side around the center,
    // small DRAW / DISCARD labels underneath. (Card back art comes from CosmeticsApplier.)
    [MenuItem("Tools/Game Screen - 5 Piles")]
    static void Piles()
    {
        DrawPileUI draw = Object.FindObjectOfType<DrawPileUI>(true);
        DiscardPileUI discard = Object.FindObjectOfType<DiscardPileUI>(true);
        if (draw == null || discard == null) { Debug.LogWarning("Piles: need DrawPileUI and DiscardPileUI — is the Game scene open?"); return; }

        Undo.SetCurrentGroupName("Game Screen - 5 Piles");
        int group = Undo.GetCurrentGroup();
        Vector2 card = new Vector2(30, 42);   // art pixels

        PileSide(draw.transform, -17, "DRAW", card);
        PileSide(discard.transform, 17, "DISCARD", card);

        // draw pile pieces
        foreach (GameObject g in new[] { draw.topCard }) if (g != null) At(g, Vector2.zero, card);
        if (draw.stackLayers != null)
            for (int i = 0; i < draw.stackLayers.Length; i++)
                if (draw.stackLayers[i] != null) At(draw.stackLayers[i], new Vector2(0, -(i + 1)), card);
        // discard pile pieces
        if (discard.stackLayers != null)
            for (int i = 0; i < discard.stackLayers.Length; i++)
                if (discard.stackLayers[i] != null) At(discard.stackLayers[i], new Vector2(0, -(i + 1)), card);
        Undo.RecordObject(discard, "Top card size");
        discard.topCardScale = card.y * PX / 220f;   // card prefab is 148 x 220 -> 42 art pixels tall

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Piles done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // pile = the object with DrawPileUI / DiscardPileUI; its parent is the old dark box.
    static void PileSide(Transform pile, float x, string word, Vector2 card)
    {
        Transform box = pile.parent;
        // old dark box: keep it (drag-and-drop still lands on it) but make it invisible and card-sized
        var bImg = box.GetComponent<Image>();
        if (bImg != null) { Undo.RecordObject(bImg, "Hide box"); bImg.color = new Color(0, 0, 0, 0); }
        At(box.gameObject, new Vector2(x, 11.5f), new Vector2(card.x + 2, card.y + 12));
        At(pile.gameObject, new Vector2(0, 5), card);    // card sits in the top of the box, label underneath
        var pImg = pile.GetComponent<Image>();
        if (pImg != null) { Undo.RecordObject(pImg, "Clear pile bg"); pImg.color = new Color(0, 0, 0, 0); }

        Transform label = box.Find("PlayZoneLabel");
        if (label != null)
        {
            At(label.gameObject, new Vector2(0, -21f), new Vector2(card.x + 10, 6));
            var t = label.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "Pile label"); t.text = word; Fixed(t, 26, TextAlignmentOptions.Center, new Color(0.75f, 0.77f, 0.83f)); }
        }
        Transform count = pile.Find("CountText");
        if (count != null) { Undo.RecordObject(count.gameObject, "Hide count"); count.gameObject.SetActive(false); }
        Debug.Log("Piles: " + word + " pile placed");
    }

    // Step 5b: the empty discard spot — the old dark square becomes a faint card-shaped slot.
    [MenuItem("Tools/Game Screen - 5b Empty Discard Slot")]
    static void EmptyDiscardSlot()
    {
        DiscardPileUI discard = Object.FindObjectOfType<DiscardPileUI>(true);
        Transform slot = discard != null ? discard.transform.Find("TopCard") : null;
        if (slot == null) { Debug.LogWarning("Empty Discard Slot: couldn't find the discard pile's TopCard"); return; }
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Undo.SetCurrentGroupName("Game Screen - 5b Empty Discard Slot");
        int group = Undo.GetCurrentGroup();
        At(slot.gameObject, Vector2.zero, new Vector2(30, 42));
        Undo.SetSiblingIndex(slot, 0, "Slot at the back");
        var img = slot.GetComponent<Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Slot look");
            img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
            img.color = new Color(0, 0, 0, 0.28f); img.raycastTarget = false;
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Empty Discard Slot done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 6: the whole bottom of the screen.
    //   Hand: no dark strip, bigger cards in a gentle overlapping fan, centered (HandFanLayout).
    //   Left column: your skater above a plate with YOU + your letters.
    //   Right column: POWER-UPS on top, TAKE LETTER and END TURN skateboard buttons under it.
    //   Turn message: centered between the piles and your hand.
    [MenuItem("Tools/Game Screen - 6 Bottom Area")]
    static void BottomArea()
    {
        Transform safe = SafeArea();
        if (safe == null) return;
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite deck  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_white.png");
        Sprite wheels= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_wheels.png");
        if (deck == null || wheels == null) { Debug.LogWarning("Bottom Area: missing deck button sprites"); return; }

        Undo.SetCurrentGroupName("Game Screen - 6 Bottom Area");
        int group = Undo.GetCurrentGroup();
        const float col = 42f;   // side column width, art pixels

        // ── hand ────────────────────────────────────────────────
        GameObject hand = Find("HandPanel");
        if (hand != null)
        {
            foreach (var lg in hand.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
            foreach (var f in hand.GetComponents<ContentSizeFitter>()) Undo.DestroyObjectImmediate(f);
            var hImg = hand.GetComponent<Image>();
            if (hImg != null) { Undo.RecordObject(hImg, "No strip"); hImg.color = new Color(0, 0, 0, 0); hImg.raycastTarget = false; }
            var fan = hand.GetComponent<HandFanLayout>();
            if (fan == null) fan = Undo.AddComponent<HandFanLayout>(hand);
            var rt = (RectTransform)hand.transform; Undo.RecordObject(rt, "Hand place");
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(860, 240);
            rt.anchoredPosition = new Vector2(0, 12);
            rt.localScale = Vector3.one * 1.3f;
            Debug.Log("Bottom Area: hand fanned");
        }
        else Debug.LogWarning("Bottom Area: couldn't find HandPanel");

        // ── turn message ────────────────────────────────────────
        GameObject status = Find("StatusText");
        if (status != null)
        {
            var rt = (RectTransform)status.transform; Undo.RecordObject(rt, "Status place");
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(1120, 64); rt.anchoredPosition = new Vector2(0, 46 * PX);
            var t = status.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "Status text"); Fixed(t, 30, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f)); }
        }

        // ── left column: your skater + YOU plate ────────────────
        LetterTrackerUI tracker = Object.FindObjectOfType<LetterTrackerUI>(true);
        GameObject you = Find("PlayerScoreText");
        GameObject plate = Child(safe, "YouPlate", typeof(Image));
        var prt = (RectTransform)plate.transform; Undo.RecordObject(prt, "You plate");
        prt.anchorMin = prt.anchorMax = prt.pivot = Vector2.zero;
        prt.sizeDelta = new Vector2(col * PX, 14 * PX); prt.anchoredPosition = new Vector2(1 * PX, 1 * PX);
        prt.localRotation = Quaternion.identity; prt.localScale = Vector3.one;
        var pi = plate.GetComponent<Image>();
        pi.sprite = tile; pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = MULT; pi.color = new Color(0.10f, 0.11f, 0.18f); pi.raycastTarget = false;
        if (you != null)
        {
            foreach (var le in you.GetComponents<LayoutElement>()) { Undo.RecordObject(le, "Ignore layout"); le.ignoreLayout = true; }
            Undo.SetTransformParent(you.transform, plate.transform, false, "YOU into plate");
            Fill(you, 0, 0);
            var t = you.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "YOU text"); Fixed(t, 26, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f)); t.richText = true; t.lineSpacing = -10; }
        }
        if (tracker != null) { Undo.RecordObject(tracker, "Two lines"); tracker.playerTwoLines = true; }
        // the idle skater is drawn in layers — move them all together above the plate
        foreach (string n in new[] { "BoardLayer", "WheelsLayer", "DeckGraphicLayer", "DeckDesignLayer", "IdleSkaterUIImage" })
        {
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (tr.name != n || EditorUtility.IsPersistent(tr) || !tr.gameObject.scene.IsValid() || tr.parent != safe) continue;
                var rt = (RectTransform)tr; Undo.RecordObject(rt, "Skater place");
                rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0);
                rt.sizeDelta = new Vector2(160, 160);
                rt.anchoredPosition = new Vector2((1 + col / 2) * PX, 16 * PX);
            }
        }

        // ── right column: POWER-UPS + skateboard buttons ────────
        GameObject end  = Find("EndTurnButton");
        GameObject take = Find("TakeLetterButton");
        if (end != null)  RightDeck(end,  deck, wheels, new Color(0.18f, 0.62f, 0.28f), 1, col);
        if (take != null) RightDeck(take, deck, wheels, new Color(0.72f, 0.16f, 0.16f), 20, col);

        GameObject bar = Find("PowerUpBar");
        if (bar != null)
        {
            if (bar.transform.parent != safe) Undo.SetTransformParent(bar.transform, safe, false, "Power-ups into safe area");
            var rt = (RectTransform)bar.transform; Undo.RecordObject(rt, "Power-ups place");
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
            rt.anchoredPosition = new Vector2(0, 40 * PX);
            Transform toggle = bar.transform.Find("ToggleButton");
            if (toggle != null)
            {
                var trt = (RectTransform)toggle; Undo.RecordObject(trt, "Toggle size");
                trt.sizeDelta = new Vector2(col * PX, 9 * PX);
                var ti = toggle.GetComponent<Image>();
                if (ti != null) { Undo.RecordObject(ti, "Toggle art"); ti.sprite = tile; ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = MULT; ti.color = new Color(0.85f, 0.63f, 0.12f); }
                foreach (var t in toggle.GetComponentsInChildren<TMP_Text>(true))
                {
                    Undo.RecordObject(t, "Toggle label");
                    Fixed(t, 26, TextAlignmentOptions.Center, new Color(0.16f, 0.11f, 0.02f));
                    Fill(t.gameObject, 0, 0);
                }
                var b = toggle.GetComponent<Button>();
                if (b != null) { Undo.RecordObject(b, "Toggle tint"); var cb = b.colors; cb.normalColor = Color.white; cb.selectedColor = Color.white; cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f); cb.pressedColor = new Color(0.75f, 0.75f, 0.75f); b.colors = cb; }
            }
            Undo.SetSiblingIndex(bar.transform, safe.childCount - 1, "Power-ups on top");
        }
        else Debug.LogWarning("Bottom Area: couldn't find PowerUpBar");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Bottom Area done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // A skateboard button in the bottom-right column, y = art pixels from the bottom.
    static void RightDeck(GameObject go, Sprite deck, Sprite wheels, Color tint, float y, float col)
    {
        DeckButton(go, deck, wheels, tint, 0, 0, null);
        var rt = (RectTransform)go.transform; Undo.RecordObject(rt, "Right column");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
        rt.sizeDelta = new Vector2(col * PX, 152);
        rt.anchoredPosition = new Vector2(0, y * PX);
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(t, "Deck label size"); t.fontSize = 30;
            var trt = (RectTransform)t.transform; trt.offsetMin = new Vector2(40, 0); trt.offsetMax = new Vector2(-40, 0);
        }
    }

    // Step 6b: hand a bit smaller and higher, gentler fan, so every card stays inside the safe area.
    [MenuItem("Tools/Game Screen - 6b Hand Fit")]
    static void HandFit()
    {
        GameObject hand = Find("HandPanel");
        var fan = hand != null ? hand.GetComponent<HandFanLayout>() : null;
        if (fan == null) { Debug.LogWarning("Hand Fit: run Game Screen - 6 Bottom Area first"); return; }
        Undo.SetCurrentGroupName("Game Screen - 6b Hand Fit");
        int group = Undo.GetCurrentGroup();
        var rt = (RectTransform)hand.transform; Undo.RecordObject(rt, "Hand fit");
        rt.localScale = Vector3.one * 1.15f;
        rt.anchoredPosition = new Vector2(0, 40);
        Undo.RecordObject(fan, "Gentler fan");
        fan.step = 118f; fan.anglePerCard = 2f; fan.arcDrop = 3f; fan.liftOnTouch = 22f;
        GameObject status = Find("StatusText");
        if (status != null) { var srt = (RectTransform)status.transform; Undo.RecordObject(srt, "Status up"); srt.anchoredPosition = new Vector2(0, 47 * PX); }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Hand Fit done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 7: the POWER-UPS pop-up — a dark panel right above the gold button with
    // two columns of slate tiles (name + how many you have), all the same size and font.
    [MenuItem("Tools/Game Screen - 7 Power-Ups Menu")]
    static void PowerUpsMenu()
    {
        GameObject panel = Find("PowerUpsPanel");
        if (panel == null) { Debug.LogWarning("Power-Ups Menu: couldn't find PowerUpsPanel — is the Game scene open?"); return; }
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Undo.SetCurrentGroupName("Game Screen - 7 Power-Ups Menu");
        int group = Undo.GetCurrentGroup();

        const float cellW = 34, cellH = 12, gap = 2, pad = 3;   // art pixels
        var grid = panel.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = Undo.AddComponent<GridLayoutGroup>(panel);
        Undo.RecordObject(grid, "Grid");
        grid.cellSize = new Vector2(cellW * PX, cellH * PX);
        grid.spacing = new Vector2(gap * PX, gap * PX);
        grid.padding = new RectOffset((int)(pad * PX), (int)(pad * PX), (int)(pad * PX), (int)(pad * PX));
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;

        int count = 0;
        foreach (Transform c in panel.transform) if (c.gameObject.activeSelf) count++;
        int rows = Mathf.CeilToInt(count / 2f);
        var rt = (RectTransform)panel.transform; Undo.RecordObject(rt, "Panel place");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
        rt.sizeDelta = new Vector2((2 * cellW + gap + 2 * pad) * PX, (rows * cellH + (rows - 1) * gap + 2 * pad) * PX);
        rt.anchoredPosition = new Vector2(0, 11 * PX);   // just above the gold POWER-UPS button

        var img = panel.GetComponent<Image>();
        if (img == null) img = Undo.AddComponent<Image>(panel);
        Undo.RecordObject(img, "Panel bg");
        img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
        img.color = new Color(0.08f, 0.09f, 0.13f, 0.96f); img.raycastTarget = true;

        foreach (Transform c in panel.transform)
        {
            var bi = c.GetComponent<Image>();
            if (bi != null) { Undo.RecordObject(bi, "Tile"); bi.sprite = tile; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = MULT; bi.color = Slate; }
            var b = c.GetComponent<Button>();
            if (b != null) { Undo.RecordObject(b, "Tile tint"); var cb = b.colors; cb.normalColor = Color.white; cb.selectedColor = Color.white; cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f); cb.pressedColor = new Color(0.75f, 0.75f, 0.75f); cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f); b.colors = cb; }
            foreach (var t in c.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Tile label");
                t.enableAutoSizing = false; t.fontSize = 26; t.color = Color.white;
                t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal;
                t.lineSpacing = -20; t.richText = true;
                Fill(t.gameObject, 0, 0);
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Power-Ups Menu done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 8: game over screen (framed, medal or winner avatar, big title, coin reward pill,
    // PLAY AGAIN + MAIN MENU skateboards) and the achievement pop-up (dark tile, inside the safe area).
    [MenuItem("Tools/Game Screen - 8 Game Over + Pop-ups")]
    static void GameOverAndPopups()
    {
        MenuManager mm = Object.FindObjectOfType<MenuManager>(true);
        if (mm == null || mm.gameOverPanel == null) { Debug.LogWarning("Game Over: no MenuManager with a gameOverPanel — is the Game scene open?"); return; }
        Sprite tile  = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Panels/panel_frame_a.png");
        Sprite deck  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_white.png");
        Sprite wheels= AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buttons/btn_deck_wheels.png");
        Sprite medal = Import("icon_medal_gold", Vector4.zero);
        Sprite coin  = Import("icon_skatecoin", Vector4.zero);
        if (frame == null || deck == null || wheels == null || medal == null || coin == null) { Debug.LogWarning("Game Over: missing sprites"); return; }

        Undo.SetCurrentGroupName("Game Screen - 8 Game Over + Pop-ups");
        int group = Undo.GetCurrentGroup();

        // ── game over ───────────────────────────────────────────
        Transform panel = mm.gameOverPanel.transform;
        Transform safe = FramedSafe(panel, frame);

        // move everything (incl. the buttons out of their row) straight into Safe
        Transform row = safe.Find("ButtonRow");
        if (row != null)
        {
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform c in row) kids.Add(c);
            foreach (var c in kids) Undo.SetTransformParent(c, safe, false, "Button out of row");
            Undo.RecordObject(row.gameObject, "Hide row"); row.gameObject.SetActive(false);
        }

        GameObject pic = Child(safe, "WinnerPicture", typeof(Image));
        At(pic, new Vector2(0, 34.5f), new Vector2(26, 26));
        var pi = pic.GetComponent<Image>(); pi.sprite = medal; pi.preserveAspect = true; pi.raycastTarget = false; pi.color = Color.white;

        TMP_Text title = mm.resultText;
        if (title != null)
        {
            Mid(title.gameObject, 0, 9.5f, 200, 16);
            Undo.RecordObject(title, "Title"); Fixed(title, 64, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f));
        }

        GameObject pill = Child(safe, "RewardPill", typeof(Image));
        At(pill, new Vector2(0, -9), new Vector2(90, 13));
        var pli = pill.GetComponent<Image>(); pli.sprite = tile; pli.type = Image.Type.Sliced; pli.pixelsPerUnitMultiplier = MULT; pli.color = new Color(0.13f, 0.14f, 0.19f); pli.raycastTarget = false;
        GameObject coinGo = Child(pill.transform, "Coin", typeof(Image));
        At(coinGo, new Vector2(-37, 0.5f), new Vector2(11, 11));
        var ci = coinGo.GetComponent<Image>(); ci.sprite = coin; ci.preserveAspect = true; ci.raycastTarget = false;
        Transform sub = safe.Find("SubtitleText");
        TMP_Text reward = sub != null ? sub.GetComponent<TMP_Text>() : null;
        if (reward != null)
        {
            Undo.SetTransformParent(sub, pill.transform, false, "Reward into pill");
            var rrt = (RectTransform)sub; Undo.RecordObject(rrt, "Reward area");
            rrt.localRotation = Quaternion.identity; rrt.localScale = Vector3.one;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(16 * PX, 1 * PX); rrt.offsetMax = new Vector2(-2 * PX, 0);
            Undo.RecordObject(reward, "Reward text"); reward.text = "1st place   +150";
            Fixed(reward, 32, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f));
        }

        GameObject again = Find("PlayAgainButton"), menu = Find("MainMenuButton");
        if (again != null) DeckButton(again, deck, wheels, new Color(0.18f, 0.62f, 0.28f), -29, -38, "PLAY AGAIN");
        if (menu != null)  DeckButton(menu,  deck, wheels, new Color(0.35f, 0.37f, 0.47f), 29, -38, "MAIN MENU");

        Undo.RecordObject(mm, "Game over look");
        mm.rewardText = reward;
        mm.winnerImage = pi;
        mm.winSprite = medal;
        var avatars = new Sprite[AINames.Avatars.Length];
        for (int i = 0; i < avatars.Length; i++) avatars[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Avatars/avatar_" + AINames.Avatars[i] + ".png");
        mm.avatarSprites = avatars;
        Debug.Log("Game Over: restyled");

        // ── achievement pop-up ──────────────────────────────────
        AchievementNotificationUI pop = Object.FindObjectOfType<AchievementNotificationUI>(true);
        if (pop != null)
        {
            Transform sa = SafeArea();
            if (sa != null && pop.transform.parent != sa) Undo.SetTransformParent(pop.transform, sa, false, "Pop-up into safe area");
            var img = pop.GetComponent<Image>();
            if (img != null) { Undo.RecordObject(img, "Pop-up look"); img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT; img.color = new Color(0.10f, 0.11f, 0.18f, 0.97f); }
            var vlg = pop.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) { Undo.RecordObject(vlg, "Pop-up padding"); vlg.padding = new RectOffset(24, 24, 20, 24); vlg.spacing = 4; vlg.childAlignment = TextAnchor.UpperCenter; }
            var prt = (RectTransform)pop.transform; Undo.RecordObject(prt, "Pop-up place");
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 1);
            prt.anchoredPosition = new Vector2(0, -28 * PX);   // just under the top player's seat
            prt.sizeDelta = new Vector2(80 * PX, prt.sizeDelta.y);
            if (pop.titleText != null) { Undo.RecordObject(pop.titleText, "Pop title"); Fixed(pop.titleText, 26, TextAlignmentOptions.Center, new Color(0.75f, 0.77f, 0.83f)); }
            if (pop.nameText  != null) { Undo.RecordObject(pop.nameText,  "Pop name");  Fixed(pop.nameText, 34, TextAlignmentOptions.Center, new Color(0.95f, 0.76f, 0.2f)); }
            if (pop.descText  != null) { Undo.RecordObject(pop.descText,  "Pop desc");  Fixed(pop.descText, 26, TextAlignmentOptions.Center, Color.white); pop.descText.textWrappingMode = TextWrappingModes.Normal; }
            Undo.SetSiblingIndex(pop.transform, pop.transform.parent.childCount - 1, "Pop-up on top");
            Debug.Log("Pop-up: restyled");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Game Over + Pop-ups done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Full-screen dim on the panel; orange frame + all contents in a "Safe" child (SafeArea).
    static Transform FramedSafe(Transform panel, Sprite frame)
    {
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
        return safe;
    }

    // Step 9: table juice — AI trash talk bubbles, letter stamp, ON E! warning (TableJuice.cs).
    [MenuItem("Tools/Game Screen - 9 Table Juice")]
    static void TableJuiceSetup()
    {
        Transform safe = SafeArea();
        if (safe == null) return;
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Undo.SetCurrentGroupName("Game Screen - 9 Table Juice");
        int group = Undo.GetCurrentGroup();
        GameObject go = Child(safe, "TableJuice");
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var tj = go.GetComponent<TableJuice>();
        if (tj == null) tj = Undo.AddComponent<TableJuice>(go);
        Undo.RecordObject(tj, "Juice art"); tj.tile = tile;
        Undo.SetSiblingIndex(go.transform, safe.childCount - 1, "Juice on top");
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Table Juice added. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 9b: AI turns a bit slower so they feel like real players thinking.
    [MenuItem("Tools/Game Screen - 9b Slower AI Turns")]
    static void SlowerAI()
    {
        var ai = Object.FindObjectOfType<AIPlayer>(true);
        if (ai == null) { Debug.LogWarning("Slower AI: no AIPlayer found — is the Game scene open?"); return; }
        Undo.RecordObject(ai, "Slower AI");
        ai.thinkTimeMin = 1.4f; ai.thinkTimeMax = 2.6f;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Slower AI: each AI now thinks 1.4 - 2.6 seconds. Press Ctrl+S to save.");
    }

    // Step 10: your own seat (bottom left) — a ring with your avatar and a little fan of your
    // card backs, matching the AI seats. Sits right above the YOU plate and replaces the tiny skater.
    [MenuItem("Tools/Game Screen - 10 Player Seat")]
    static void PlayerSeatSetup()
    {
        Transform safe = SafeArea();
        if (safe == null) return;
        LetterTrackerUI tracker = Object.FindObjectOfType<LetterTrackerUI>(true);
        if (tracker == null) { Debug.LogWarning("Player Seat: no LetterTrackerUI — is the Game scene open?"); return; }
        Sprite disc = Import("seat_disc", Vector4.zero);
        Sprite mask = Import("seat_face_mask", Vector4.zero);
        if (disc == null || mask == null) return;
        var avatars = new Sprite[AINames.Avatars.Length];
        for (int i = 0; i < avatars.Length; i++) avatars[i] = ImportAt("Assets/Sprites/Avatars/avatar_" + AINames.Avatars[i] + ".png");

        Undo.SetCurrentGroupName("Game Screen - 10 Player Seat");
        int group = Undo.GetCurrentGroup();

        // seat: centered over the left column (42 art px wide), just above the YOU plate (top at 15 px)
        GameObject seat = Child(safe, "PlayerSeat");
        var srt = (RectTransform)seat.transform; Undo.RecordObject(srt, "Seat place");
        srt.anchorMin = srt.anchorMax = Vector2.zero; srt.pivot = new Vector2(0.5f, 0.5f);
        srt.localRotation = Quaternion.identity; srt.localScale = Vector3.one;
        srt.sizeDelta = new Vector2(42 * PX, 30 * PX);
        srt.anchoredPosition = new Vector2(22 * PX, 31 * PX);
        var ps = seat.GetComponent<PlayerSeat>();
        if (ps == null) ps = Undo.AddComponent<PlayerSeat>(seat);
        Undo.RecordObject(ps, "Seat refs");

        // card backs fanned behind the ring (same spacing and tilt as the AI fans)
        GameObject fan = Child(seat.transform, "CardFan");
        At(fan, Vector2.zero, new Vector2(22, 22));
        ps.fanCards = new Image[3];
        for (int k = 0; k < 3; k++)
        {
            float j = k - 1;
            GameObject c = Child(fan.transform, "Card" + k, typeof(Image));
            var crt = (RectTransform)c.transform; Undo.RecordObject(crt, "Fan card");
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.localScale = Vector3.one;
            crt.sizeDelta = new Vector2(12 * PX, 17 * PX);
            crt.anchoredPosition = new Vector2(j * 32f, 16f - Mathf.Abs(j) * 8f);
            crt.localRotation = Quaternion.Euler(0, 0, -j * 18f);
            var ci = c.GetComponent<Image>(); ci.raycastTarget = false; ci.preserveAspect = true;
            ps.fanCards[k] = ci;
        }

        // ring -> round mask -> your face
        GameObject ringGo = Child(seat.transform, "Ring", typeof(Image));
        At(ringGo, Vector2.zero, new Vector2(22, 22));
        var ri = ringGo.GetComponent<Image>(); Undo.RecordObject(ri, "Ring");
        ri.sprite = disc; ri.color = new Color(0.23f, 0.24f, 0.32f); ri.raycastTarget = false;
        GameObject maskGo = Child(ringGo.transform, "FaceMask", typeof(Image), typeof(Mask));
        At(maskGo, Vector2.zero, new Vector2(18, 18));
        var mi = maskGo.GetComponent<Image>(); mi.sprite = mask; mi.color = Color.white; mi.raycastTarget = false;
        maskGo.GetComponent<Mask>().showMaskGraphic = false;
        GameObject face = Child(maskGo.transform, "Face", typeof(Image));
        At(face, Vector2.zero, new Vector2(18, 18));
        var fi = face.GetComponent<Image>(); Undo.RecordObject(fi, "Face");
        fi.sprite = avatars[0]; fi.color = Color.white; fi.raycastTarget = false;

        Undo.RecordObject(tracker, "Player avatar");
        tracker.playerAvatarImage = fi;
        if (tracker.avatarSprites == null || tracker.avatarSprites.Length == 0) tracker.avatarSprites = avatars;

        // hide the tiny idle skater (all its layers) — your ring replaces it
        foreach (string n in new[] { "BoardLayer", "WheelsLayer", "DeckGraphicLayer", "DeckDesignLayer", "IdleSkaterUIImage" })
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (tr.name != n || EditorUtility.IsPersistent(tr) || !tr.gameObject.scene.IsValid() || tr.parent != safe) continue;
                Undo.RecordObject(tr.gameObject, "Hide skater");
                tr.gameObject.SetActive(false);
            }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Player Seat done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Step 10b: the yellow turn message ("YOUR TURN! PLAY A CARD...") bigger so it's easy to read.
    [MenuItem("Tools/Game Screen - 10b Bigger Turn Message")]
    static void BiggerStatus()
    {
        GameObject status = Find("StatusText");
        if (status == null) { Debug.LogWarning("Bigger Turn Message: couldn't find StatusText — is the Game scene open?"); return; }
        var t = status.GetComponent<TMP_Text>();
        var rt = (RectTransform)status.transform;
        Undo.RecordObject(rt, "Status size");
        rt.sizeDelta = new Vector2(1400, 72);
        if (t != null)
        {
            Undo.RecordObject(t, "Status text");
            t.enableAutoSizing = true;          // 42 normally, shrinks only if a long message won't fit
            t.fontSizeMax = 42; t.fontSizeMin = 30; t.fontSize = 42;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Bigger Turn Message done (size 42). Press Ctrl+S to save.");
    }

    // Step 10c: "YOU" and your letters on the YOU plate bigger (26 -> 34).
    [MenuItem("Tools/Game Screen - 10c Bigger YOU Plate")]
    static void BiggerYou()
    {
        GameObject you = Find("PlayerScoreText");
        var t = you != null ? you.GetComponent<TMP_Text>() : null;
        if (t == null) { Debug.LogWarning("Bigger YOU Plate: couldn't find PlayerScoreText — is the Game scene open?"); return; }
        Undo.RecordObject(t, "YOU size");
        t.enableAutoSizing = false;
        t.fontSize = 34;
        t.lineSpacing = -14;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Bigger YOU Plate done (size 34). Press Ctrl+S to save.");
    }

    // Step 11: BIG HAND power-up button (hold 1 more card for the rest of the game).
    // Copies the SHIELD tile, points it at PowerUpManager.UseBigHand, re-lays out the menu,
    // and sets up the shop art (Resources/ShopPreviews/pu_hand.png).
    [MenuItem("Tools/Game Screen - 11 Big Hand Power-Up")]
    static void BigHandPowerUp()
    {
        var mgr = Object.FindObjectOfType<PowerUpManager>(true);
        GameObject panel = Find("PowerUpsPanel");
        if (mgr == null || panel == null) { Debug.LogWarning("Big Hand: need PowerUpManager and PowerUpsPanel — is the Game scene open?"); return; }
        ImportAt("Assets/Resources/ShopPreviews/pu_hand.png");

        Undo.SetCurrentGroupName("Game Screen - 11 Big Hand Power-Up");
        int group = Undo.GetCurrentGroup();

        Transform existing = panel.transform.Find("BigHandButton");
        GameObject b;
        if (existing != null) b = existing.gameObject;
        else
        {
            Transform src = panel.transform.Find("ShieldButton");
            if (src == null && panel.transform.childCount > 0) src = panel.transform.GetChild(panel.transform.childCount - 1);
            if (src == null) { Debug.LogWarning("Big Hand: no power-up button to copy"); return; }
            b = Object.Instantiate(src.gameObject, panel.transform);
            b.name = "BigHandButton";
            Undo.RegisterCreatedObjectUndo(b, "Big Hand button");
        }
        b.SetActive(true);

        var btn = b.GetComponent<Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Big Hand click");
            for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, mgr.UseBigHand);
        }
        var label = b.GetComponentInChildren<TMP_Text>(true);
        if (label != null) { Undo.RecordObject(label, "Big Hand label"); label.text = "BIG HAND\n<size=80%>x0</size>"; }
        Undo.RecordObject(mgr, "Big Hand label ref");
        mgr.bigHandLabel = label;

        Undo.CollapseUndoOperations(group);
        PowerUpsMenu();   // re-lay out the menu: 6 tiles, 3 rows
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Big Hand power-up added. Press Ctrl+S to save.");
    }

    // Step 10d: the AIs' S-K-A-T-E letters bigger (26 -> 34, same as your YOU plate).
    [MenuItem("Tools/Game Screen - 10d Bigger AI Letters")]
    static void BiggerAILetters()
    {
        int done = 0;
        for (int n = 1; n <= 3; n++)
        {
            GameObject g = Find("AI" + n + "ScoreText");
            var t = g != null ? g.GetComponent<TMP_Text>() : null;
            if (t == null) { Debug.LogWarning("Bigger AI Letters: couldn't find AI" + n + "ScoreText"); continue; }
            Undo.RecordObject(t, "AI letters size");
            t.enableAutoSizing = false;
            t.fontSize = 34;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            done++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Bigger AI Letters: " + done + " of 3 done (size 34). Press Ctrl+S to save.");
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
