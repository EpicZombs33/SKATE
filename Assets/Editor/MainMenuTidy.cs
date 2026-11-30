#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

/// <summary>
/// Tools > Tidy Main Menu
/// One-click cleanup for the MainMenu scene:
///   1. Moves LootBoxBtn into the Shop panel (top-right corner).
///   2. Moves MenuCoinLabel (token count) to the top-right corner.
///   3. Turns GetTokensButton into a small "+" button next to the token count.
/// Everything is recorded with Undo, so Ctrl+Z reverts it.
/// </summary>
public static class MainMenuTidy
{
    [MenuItem("Tools/Tidy Main Menu")]
    static void Tidy()
    {
        Undo.SetCurrentGroupName("Tidy Main Menu");
        int group = Undo.GetCurrentGroup();

        // ── 1. LOOT BOX into the Shop panel ───────────────────────
        GameObject lootBtn = FindInScene("LootBoxBtn");
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (lootBtn != null && shop != null && shop.panel != null)
        {
            Undo.SetTransformParent(lootBtn.transform, shop.panel.transform, "Move Loot Box");
            var rt = (RectTransform)lootBtn.transform;
            Undo.RecordObject(rt, "Place Loot Box");
            Place(rt, new Vector2(1, 1), new Vector2(-170, -60), new Vector2(260, 60), new Vector2(0.5f, 0.5f));
            lootBtn.transform.SetAsLastSibling();
            Debug.Log("Tidy: LOOT BOX moved into " + shop.panel.name);
        }
        else Debug.LogWarning("Tidy: couldn't find LootBoxBtn or the Shop panel — skipped.");

        // ── 2. Token count to the top-right ───────────────────────
        GameObject coin = FindInScene("MenuCoinLabel");
        if (coin != null)
        {
            var rt = (RectTransform)coin.transform;
            Undo.RecordObject(rt, "Move Token Count");
            Place(rt, new Vector2(1, 1), new Vector2(-110, -30), new Vector2(420, 56), new Vector2(1, 1));
            var txt = coin.GetComponent<TMP_Text>();
            if (txt != null)
            {
                Undo.RecordObject(txt, "Align Token Count");
                txt.alignment = TextAlignmentOptions.MidlineRight;
            }
        }
        else Debug.LogWarning("Tidy: couldn't find MenuCoinLabel — skipped.");

        // ── 3. GET TOKENS -> small "+" button ─────────────────────
        GameObject getBtn = FindInScene("GetTokensButton");
        if (getBtn != null)
        {
            var rt = (RectTransform)getBtn.transform;
            Undo.RecordObject(rt, "Move Get Tokens");
            Place(rt, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(56, 56), new Vector2(1, 1));
            var label = getBtn.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                Undo.RecordObject(label, "Plus Label");
                label.text = "+";
                label.enableAutoSizing = false;
                label.fontSize = 44;
                label.alignment = TextAlignmentOptions.Center;
            }
        }
        else Debug.LogWarning("Tidy: couldn't find GetTokensButton — skipped.");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Tidy Main Menu done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Tidy Main Menu - Fix Layers")]
    static void FixLayers()
    {
        Undo.SetCurrentGroupName("Tidy Main Menu - Fix Layers");
        int group = Undo.GetCurrentGroup();

        // Loot Box: top-LEFT of the shop (top-right had the shop's token count)
        GameObject lootBtn = FindInScene("LootBoxBtn");
        if (lootBtn != null)
        {
            var rt = (RectTransform)lootBtn.transform;
            Undo.RecordObject(rt, "Move Loot Box Left");
            Place(rt, new Vector2(0, 1), new Vector2(170, -60), new Vector2(260, 60), new Vector2(0.5f, 0.5f));
        }

        // Corner buttons: put them right after MainMenuPanel so every other
        // panel (Credits, How To Play, Difficulty, Shop...) draws on top of them.
        GameObject menuPanel = FindInScene("MainMenuPanel");
        if (menuPanel != null)
        {
            Transform parent = menuPanel.transform.parent;
            int idx = menuPanel.transform.GetSiblingIndex() + 1;
            foreach (string n in new[] { "MenuCoinLabel", "GetTokensButton", "HowToPlayButton", "SettingsButton" })
            {
                GameObject go = FindInScene(n);
                if (go == null || go.transform.parent != parent) { Debug.LogWarning("Fix Layers: skipped " + n); continue; }
                Undo.SetSiblingIndex(go.transform, idx, "Reorder " + n);
                idx = go.transform.GetSiblingIndex() + 1;
                Debug.Log("Fix Layers: moved " + n + " under the other panels");
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Fix Layers done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    const string IconFolder = "Assets/Sprites/Icons/";

    [MenuItem("Tools/Tidy Main Menu - Icons")]
    static void Icons()
    {
        // 1. Import settings: crisp pixel sprites
        foreach (string f in new[] { "icon_help", "icon_daily", "icon_settings", "icon_plus", "icon_notify_dot" })
        {
            var imp = AssetImporter.GetAtPath(IconFolder + f + ".png") as TextureImporter;
            if (imp == null) { Debug.LogWarning("Icons: missing " + f + ".png"); continue; }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        Undo.SetCurrentGroupName("Tidy Main Menu - Icons");
        int group = Undo.GetCurrentGroup();

        // 2. DAILY: take it out of the middle button stack
        GameObject menuPanel = FindInScene("MainMenuPanel");
        GameObject daily = FindInScene("DailyBtn");
        if (daily != null && menuPanel != null)
        {
            Undo.SetTransformParent(daily.transform, menuPanel.transform.parent, "Move Daily");
            Undo.SetSiblingIndex(daily.transform, menuPanel.transform.GetSiblingIndex() + 1, "Order Daily");
            var le = daily.GetComponent<UnityEngine.UI.LayoutElement>();
            if (le != null) { Undo.RecordObject(le, "Daily layout"); le.ignoreLayout = true; }
        }

        // 3. Icon buttons
        MakeIcon("HowToPlayButton", "icon_help",     new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40),    new Vector2(88, 96));
        MakeIcon("SettingsButton",  "icon_settings", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40),   new Vector2(88, 96));
        MakeIcon("DailyBtn",        "icon_daily",    new Vector2(1, 0), new Vector2(1, 0), new Vector2(-148, 40),  new Vector2(88, 96));
        MakeIcon("GetTokensButton", "icon_plus",     new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -24),  new Vector2(64, 70));

        // token count sits just left of the + tile
        GameObject coin = FindInScene("MenuCoinLabel");
        if (coin != null)
        {
            var rt = (RectTransform)coin.transform;
            Undo.RecordObject(rt, "Token Count");
            Place(rt, new Vector2(1, 1), new Vector2(-116, -30), new Vector2(420, 56), new Vector2(1, 1));
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Icons done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Tidy Main Menu - Daily Dot")]
    static void DailyDot()
    {
        GameObject daily = FindInScene("DailyBtn");
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "icon_notify_dot.png");
        if (daily == null || s == null) { Debug.LogWarning("Daily Dot: couldn't find DailyBtn or icon_notify_dot.png"); return; }

        Undo.SetCurrentGroupName("Tidy Main Menu - Daily Dot");
        int group = Undo.GetCurrentGroup();

        Transform existing = daily.transform.Find("NotifyDot");
        GameObject dot = existing != null ? existing.gameObject : null;
        if (dot == null)
        {
            dot = new GameObject("NotifyDot", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            Undo.RegisterCreatedObjectUndo(dot, "Create Dot");
            dot.transform.SetParent(daily.transform, false);
        }
        var img = dot.GetComponent<UnityEngine.UI.Image>();
        img.sprite = s;
        img.preserveAspect = true;
        img.raycastTarget = false;     // taps go through to the button
        Place((RectTransform)dot.transform, new Vector2(1, 1), new Vector2(10, 10), new Vector2(32, 32), new Vector2(1, 1));
        dot.transform.SetAsLastSibling();

        var notify = daily.GetComponent<DailyNotifyDot>();
        if (notify == null) notify = Undo.AddComponent<DailyNotifyDot>(daily);
        Undo.RecordObject(notify, "Wire Dot");
        notify.dot = dot;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Daily Dot done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    const string BoardPath = "Assets/Sprites/Buttons/btn_board_white.png";

    [MenuItem("Tools/Tidy Main Menu - Board Buttons")]
    static void BoardButtons()
    {
        var imp = AssetImporter.GetAtPath(BoardPath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Board Buttons: missing " + BoardPath); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.spriteBorder = new Vector4(8, 0, 8, 0);   // left, bottom, right, top: keep nose + tail from stretching
        imp.SaveAndReimport();

        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(BoardPath);
        if (s == null) { Debug.LogWarning("Board Buttons: couldn't load sprite"); return; }

        Undo.SetCurrentGroupName("Tidy Main Menu - Board Buttons");
        int group = Undo.GetCurrentGroup();

        Board("PlayButton",         s, new Color(0.18f, 0.62f, 0.28f));   // green
        Board("AchievementsButton", s, new Color(0.35f, 0.37f, 0.47f));   // slate
        Board("ShopButton",         s, new Color(0.85f, 0.63f, 0.12f));   // gold

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Board Buttons done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void Board(string objName, Sprite s, Color tint)
    {
        GameObject go = FindInScene(objName);
        if (go == null) { Debug.LogWarning("Board Buttons: couldn't find " + objName); return; }
        var img = go.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Board " + objName);
            img.sprite = s;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.2f;   // draws the pixel art 5x bigger
            img.preserveAspect = false;
            img.color = tint;
        }
        var btn = go.GetComponent<UnityEngine.UI.Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Board tint " + objName);
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            cb.selectedColor = Color.white;
            btn.colors = cb;
        }
        Debug.Log("Board Buttons: " + objName);
    }

    const string DeckPath   = "Assets/Sprites/Buttons/btn_deck_white.png";
    const string WheelsPath = "Assets/Sprites/Buttons/btn_deck_wheels.png";

    [MenuItem("Tools/Tidy Main Menu - Deck Buttons")]
    static void DeckButtons()
    {
        foreach (string path in new[] { DeckPath, WheelsPath })
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("Deck Buttons: missing " + path); return; }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.spriteBorder = new Vector4(15, 0, 15, 0);   // nose, tail and wheels never stretch
            imp.SaveAndReimport();
        }
        Sprite deck   = AssetDatabase.LoadAssetAtPath<Sprite>(DeckPath);
        Sprite wheels = AssetDatabase.LoadAssetAtPath<Sprite>(WheelsPath);
        if (deck == null || wheels == null) { Debug.LogWarning("Deck Buttons: couldn't load sprites"); return; }

        Undo.SetCurrentGroupName("Tidy Main Menu - Deck Buttons");
        int group = Undo.GetCurrentGroup();

        DeckButton("PlayButton",         deck, wheels, new Color(0.18f, 0.62f, 0.28f));   // green
        DeckButton("AchievementsButton", deck, wheels, new Color(0.35f, 0.37f, 0.47f));   // slate
        DeckButton("ShopButton",         deck, wheels, new Color(0.85f, 0.63f, 0.12f));   // gold

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Deck Buttons done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void DeckButton(string objName, Sprite deck, Sprite wheels, Color tint)
    {
        GameObject go = FindInScene(objName);
        if (go == null) { Debug.LogWarning("Deck Buttons: couldn't find " + objName); return; }
        var rt = (RectTransform)go.transform;
        float h = Mathf.Max(20f, rt.rect.height);
        float mult = deck.rect.height / h;            // pixel art scaled to fill the button height

        // board (tinted)
        Board(objName, deck, tint);
        var img = go.GetComponent<UnityEngine.UI.Image>();
        if (img != null) { Undo.RecordObject(img, "Deck mult"); img.pixelsPerUnitMultiplier = mult; }

        // wheels (not tinted) — child image under the label
        Transform wt = go.transform.Find("Wheels");
        GameObject w = wt != null ? wt.gameObject : null;
        if (w == null)
        {
            w = new GameObject("Wheels", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            Undo.RegisterCreatedObjectUndo(w, "Wheels");
            w.transform.SetParent(go.transform, false);
        }
        w.transform.SetAsFirstSibling();
        var wrt = (RectTransform)w.transform;
        wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
        wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
        var wimg = w.GetComponent<UnityEngine.UI.Image>();
        wimg.sprite = wheels;
        wimg.type = UnityEngine.UI.Image.Type.Sliced;
        wimg.pixelsPerUnitMultiplier = mult;
        wimg.color = Color.white;
        wimg.raycastTarget = false;

        // nudge the label up onto the board part (the wheels take the bottom)
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject == go) continue;
            var trt = (RectTransform)t.transform;
            Undo.RecordObject(trt, "Label up");
            trt.anchorMin = new Vector2(0, 0.30f);
            trt.anchorMax = new Vector2(1, 0.86f);
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        }
    }

    // Background pixels are 8 canvas units (1920 / 240). Match that on the deck buttons.
    [MenuItem("Tools/Tidy Main Menu - Deck Size")]
    static void DeckSize()
    {
        Undo.SetCurrentGroupName("Tidy Main Menu - Deck Size");
        int group = Undo.GetCurrentGroup();
        const float PixelUnits = 8f;

        foreach (string n in new[] { "PlayButton", "AchievementsButton", "ShopButton" })
        {
            GameObject go = FindInScene(n);
            if (go == null) { Debug.LogWarning("Deck Size: couldn't find " + n); continue; }
            var img = go.GetComponent<UnityEngine.UI.Image>();
            if (img == null || img.sprite == null) continue;

            float h = img.sprite.rect.height * PixelUnits;          // 19 px -> 152 units
            float mult = 1f / PixelUnits * (100f / img.sprite.pixelsPerUnit);

            var rt = (RectTransform)go.transform;
            Undo.RecordObject(rt, "Deck height");
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            var le = go.GetComponent<UnityEngine.UI.LayoutElement>();
            if (le != null) { Undo.RecordObject(le, "Deck height"); le.preferredHeight = h; le.minHeight = h; }

            Undo.RecordObject(img, "Deck pixels");
            img.pixelsPerUnitMultiplier = mult;
            Transform w = go.transform.Find("Wheels");
            if (w != null)
            {
                var wimg = w.GetComponent<UnityEngine.UI.Image>();
                Undo.RecordObject(wimg, "Wheel pixels");
                wimg.pixelsPerUnitMultiplier = mult;
            }

            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.gameObject == go) continue;
                Undo.RecordObject(t, "Label size");
                t.enableAutoSizing = true;
                t.fontSizeMin = 20;
                t.fontSizeMax = 40;
                var trt = (RectTransform)t.transform;
                Undo.RecordObject(trt, "Label area");
                // board body only: between the kicktails, above the wheels
                trt.anchorMin = new Vector2(0, 0.36f);
                trt.anchorMax = new Vector2(1, 0.80f);
                trt.offsetMin = new Vector2(70, 0);
                trt.offsetMax = new Vector2(-70, 0);
            }
            Debug.Log("Deck Size: " + n + " -> height " + h);
        }

        GameObject groupGo = FindInScene("ButtonGroup");
        if (groupGo != null)
        {
            var vlg = groupGo.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            if (vlg != null) { Undo.RecordObject(vlg, "Spacing"); vlg.spacing = 4; }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Deck Size done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    const string FramePath = "Assets/Sprites/Panels/panel_frame_a.png";

    [MenuItem("Tools/Tidy Main Menu - Panels")]
    static void Panels()
    {
        var imp = AssetImporter.GetAtPath(FramePath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Panels: missing " + FramePath); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.spriteBorder = new Vector4(8, 8, 8, 8);
        imp.SaveAndReimport();
        Sprite frame  = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
        Sprite deck   = AssetDatabase.LoadAssetAtPath<Sprite>(DeckPath);
        Sprite wheels = AssetDatabase.LoadAssetAtPath<Sprite>(WheelsPath);
        if (frame == null || deck == null || wheels == null) { Debug.LogWarning("Panels: missing sprites"); return; }

        Undo.SetCurrentGroupName("Tidy Main Menu - Panels");
        int group = Undo.GetCurrentGroup();

        string[] panelNames = { "ShopPanel", "AchievementsPanel", "HowToPlayPanel", "CreditsPanel", "SettingsPanel",
                                "DifficultyPanel", "TokenStorePanel", "LootBoxPanel", "DailyPanel" };
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (EditorUtility.IsPersistent(t) || !t.gameObject.scene.IsValid()) continue;
            if (System.Array.IndexOf(panelNames, t.name) < 0) continue;

            var img = t.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                Undo.RecordObject(img, "Panel frame");
                img.sprite = frame;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.125f;   // 8 units per pixel, same as the background
                img.color = Color.white;
            }

            bool isDaily = t.name == "DailyPanel";
            foreach (var btn in t.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label == null) continue;
                string word = label.text.Trim().ToUpper();
                if (word != "CLOSE" && word != "BACK") continue;
                Color tint = word == "CLOSE" ? new Color(0.72f, 0.16f, 0.16f) : new Color(0.35f, 0.37f, 0.47f);
                PanelDeckButton(btn.gameObject, deck, wheels, tint, isDaily);
            }
            Debug.Log("Panels: framed " + t.name);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Panels done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void PanelDeckButton(GameObject go, Sprite deck, Sprite wheels, Color tint, bool topLeft)
    {
        const float h = 152f, w = 400f, mult = 0.125f;
        var rt = (RectTransform)go.transform;
        Undo.RecordObject(rt, "Panel button");
        if (topLeft) Place(rt, new Vector2(0, 1), new Vector2(24, -8), new Vector2(w, h), new Vector2(0, 1));
        else         Place(rt, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(w, h), new Vector2(0.5f, 0));

        var img = go.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Panel button art");
            img.sprite = deck;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = mult;
            img.preserveAspect = false;
            img.color = tint;
        }
        var b = go.GetComponent<UnityEngine.UI.Button>();
        if (b != null)
        {
            Undo.RecordObject(b, "Panel button tint");
            var cb = b.colors;
            cb.normalColor = Color.white; cb.selectedColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            b.colors = cb;
        }

        Transform wt = go.transform.Find("Wheels");
        GameObject wgo = wt != null ? wt.gameObject : null;
        if (wgo == null)
        {
            wgo = new GameObject("Wheels", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            Undo.RegisterCreatedObjectUndo(wgo, "Wheels");
            wgo.transform.SetParent(go.transform, false);
        }
        wgo.transform.SetAsFirstSibling();
        var wrt = (RectTransform)wgo.transform;
        wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
        wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
        var wimg = wgo.GetComponent<UnityEngine.UI.Image>();
        wimg.sprite = wheels; wimg.type = UnityEngine.UI.Image.Type.Sliced;
        wimg.pixelsPerUnitMultiplier = mult; wimg.color = Color.white; wimg.raycastTarget = false;

        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject == go) continue;
            Undo.RecordObject(t, "Label");
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 40;
            t.alignment = TextAlignmentOptions.Center;          // centered left-right and top-bottom
            var trt = (RectTransform)t.transform;
            Undo.RecordObject(trt, "Label area");
            trt.anchorMin = new Vector2(0, 0.36f); trt.anchorMax = new Vector2(1, 0.80f);
            trt.offsetMin = new Vector2(70, 0);    trt.offsetMax = new Vector2(-70, 0);
        }
    }

    static void MakeIcon(string objName, string sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject go = FindInScene(objName);
        if (go == null) { Debug.LogWarning("Icons: couldn't find " + objName); return; }
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + sprite + ".png");
        if (s == null) { Debug.LogWarning("Icons: couldn't load " + sprite); return; }

        var img = go.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Icon " + objName);
            img.sprite = s;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        var btn = go.GetComponent<UnityEngine.UI.Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Icon tint " + objName);
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            cb.selectedColor = Color.white;
            btn.colors = cb;
        }
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject == go) continue;   // never hide the button itself
            Undo.RecordObject(t.gameObject, "Hide label");
            t.gameObject.SetActive(false);
        }
        var rt = (RectTransform)go.transform;
        Undo.RecordObject(rt, "Place " + objName);
        Place(rt, anchor, pos, size, pivot);
        Debug.Log("Icons: " + objName + " -> " + sprite);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    // Finds an object by name in the open scene, including inactive ones.
    static GameObject FindInScene(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name != name) continue;
            if (EditorUtility.IsPersistent(t)) continue;          // skip prefabs/assets
            if (!t.gameObject.scene.IsValid()) continue;
            return t.gameObject;
        }
        return null;
    }
}
#endif
