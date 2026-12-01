#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Shop
/// Re-skins the existing Shop panel to the pixel-art design:
/// chunky tabs, a sideways row of item cards, token pill, gold Loot Box tile,
/// and the CLOSE deck lifted off the orange rim.
/// ShopUI.cs is unchanged — it still fills names/prices and tints the buttons.
/// Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class ShopRestyle
{
    const string UI = "Assets/Sprites/UI/";
    const float PX = 8f;                 // canvas units per art pixel (matches the background)
    const float MULT = 1f / PX;          // pixelsPerUnitMultiplier for sliced sprites

    [MenuItem("Tools/Restyle Shop")]
    static void Restyle()
    {
        Sprite tile = Import("ui_tile_white", new Vector4(4, 4, 4, 4));
        Sprite card = Import("ui_card_bg",    new Vector4(5, 5, 5, 5));
        Sprite coin = Import("icon_coin",     Vector4.zero);
        if (tile == null || card == null || coin == null) { Debug.LogWarning("Restyle Shop: missing sprites in " + UI); return; }

        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (shop == null || shop.panel == null) { Debug.LogWarning("Restyle Shop: no ShopUI found"); return; }
        Transform panel = shop.panel.transform;

        Undo.SetCurrentGroupName("Restyle Shop");
        int group = Undo.GetCurrentGroup();

        // ── Tab colors used by ShopUI ─────────────────────────────
        Undo.RecordObject(shop, "Shop colors");
        shop.tabActiveColor = new Color(0.95f, 0.45f, 0.10f);   // orange
        shop.tabIdleColor   = new Color(0.17f, 0.19f, 0.25f);   // slate

        // ── Title ────────────────────────────────────────────────
        Transform title = panel.Find("ShopTitle");
        if (title != null) Anchor(title, new Vector2(0.3f, 0.86f), new Vector2(0.7f, 0.98f));

        // ── Token pill (top-right) ───────────────────────────────
        if (shop.coinText != null)
        {
            Transform ct = shop.coinText.transform;
            var pill = ct.GetComponent<Image>();
            if (pill == null) pill = Undo.AddComponent<Image>(ct.gameObject);
            Skin(pill, tile, new Color(0.13f, 0.14f, 0.19f));
            var rt = (RectTransform)ct;
            Undo.RecordObject(rt, "Pill");
            Place(rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -64), new Vector2(46 * PX, 11 * PX));
            Undo.RecordObject(shop.coinText, "Pill text");
            shop.coinText.alignment = TextAlignmentOptions.MidlineRight;
            shop.coinText.enableAutoSizing = true; shop.coinText.fontSizeMin = 16; shop.coinText.fontSizeMax = 34;
            shop.coinText.margin = new Vector4(10 * PX, 0, 3 * PX, 1 * PX);

            Transform ci = ct.Find("CoinIcon");
            GameObject icon = ci != null ? ci.gameObject : null;
            if (icon == null)
            {
                icon = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(icon, "Coin icon");
                icon.transform.SetParent(ct, false);
            }
            var ii = icon.GetComponent<Image>(); ii.sprite = coin; ii.raycastTarget = false; ii.preserveAspect = true;
            Place((RectTransform)icon.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2 * PX, 1 * PX), new Vector2(7 * PX, 7 * PX));
        }

        // ── Loot Box tile (top-left) ─────────────────────────────
        Transform loot = panel.Find("LootBoxBtn");
        if (loot != null)
        {
            Skin(loot.GetComponent<Image>(), tile, new Color(0.85f, 0.63f, 0.12f));
            Place((RectTransform)loot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -64), new Vector2(40 * PX, 14 * PX));
            foreach (var t in loot.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Loot label");
                t.color = new Color(0.16f, 0.11f, 0.02f);
                t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 30;
                t.margin = new Vector4(0, 0, 0, 2 * PX);
            }
        }

        // ── Tabs ─────────────────────────────────────────────────
        Transform tabs1 = panel.Find("Tabs"), tabs2 = panel.Find("Tabs2");
        if (tabs1 != null) { Anchor(tabs1, new Vector2(0.058f, 0.763f), new Vector2(0.942f, 0.844f)); Spacing(tabs1, 3 * PX); }
        if (tabs2 != null) { Anchor(tabs2, new Vector2(0.058f, 0.689f), new Vector2(0.942f, 0.763f)); Spacing(tabs2, 3 * PX); }
        if (shop.tabs != null)
            foreach (var b in shop.tabs)
            {
                if (b == null) continue;
                Skin(b.GetComponent<Image>(), tile, Color.white);
                foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
                {
                    Undo.RecordObject(t, "Tab label");
                    t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 26;
                    t.margin = new Vector4(0, 0, 0, 2 * PX);
                }
            }

        // ── Scroll area: sideways row of cards ───────────────────
        Transform scroll = panel.Find("ScrollView");
        if (scroll != null)
        {
            Anchor(scroll, new Vector2(0.058f, 0.215f), new Vector2(0.942f, 0.69f));
            var sr = scroll.GetComponent<ScrollRect>();
            if (sr != null) { Undo.RecordObject(sr, "Scroll"); sr.horizontal = true; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Clamped; }
            var sImg = scroll.GetComponent<Image>();
            if (sImg != null) { Undo.RecordObject(sImg, "Scroll bg"); sImg.color = new Color(0, 0, 0, 0); }
        }

        if (shop.contentParent != null)
        {
            GameObject content = shop.contentParent.gameObject;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) Undo.DestroyObjectImmediate(vlg);
            var hlg = content.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = Undo.AddComponent<HorizontalLayoutGroup>(content);
            hlg.spacing = 3 * PX; hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            var fit = content.GetComponent<ContentSizeFitter>();
            if (fit == null) fit = Undo.AddComponent<ContentSizeFitter>(content);
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var crt = (RectTransform)content.transform;
            Undo.RecordObject(crt, "Content");
            crt.anchorMin = new Vector2(0, 0); crt.anchorMax = new Vector2(0, 1); crt.pivot = new Vector2(0, 0.5f);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        }

        // ── Item card template ───────────────────────────────────
        if (shop.entryPrefab != null)
        {
            GameObject row = shop.entryPrefab;
            var rowHlg = row.GetComponent<HorizontalLayoutGroup>();
            if (rowHlg != null) Undo.DestroyObjectImmediate(rowHlg);
            Skin(row.GetComponent<Image>(), card, Color.white);
            var le = row.GetComponent<LayoutElement>();
            if (le == null) le = Undo.AddComponent<LayoutElement>(row);
            Undo.RecordObject(le, "Card size");
            le.minWidth = le.preferredWidth = 40 * PX;
            le.minHeight = le.preferredHeight = 62 * PX;

            Transform sw = row.transform.Find("Swatch");
            if (sw != null) Place((RectTransform)sw, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -3 * PX), new Vector2(30 * PX, 42 * PX));
            Transform nm = row.transform.Find("Name");
            if (nm != null)
            {
                Place((RectTransform)nm, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -45 * PX), new Vector2(38 * PX, 7 * PX));
                var t = nm.GetComponent<TMP_Text>();
                if (t != null) { Undo.RecordObject(t, "Name"); t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 30; }
            }
            Transform cat = row.transform.Find("Category");
            if (cat != null) { Undo.RecordObject(cat.gameObject, "Hide category"); cat.gameObject.SetActive(false); }
            Transform act = row.transform.Find("ActionButton");
            if (act != null)
            {
                Skin(act.GetComponent<Image>(), tile, Color.white);
                Place((RectTransform)act, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 3 * PX), new Vector2(32 * PX, 11 * PX));
                foreach (var t in act.GetComponentsInChildren<TMP_Text>(true))
                {
                    Undo.RecordObject(t, "Price label");
                    t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 28;
                    t.margin = new Vector4(0, 0, 0, 2 * PX);
                }
            }
        }

        // ── CLOSE: off the orange rim ────────────────────────────
        Transform close = panel.Find("ShopCloseButton");
        if (close != null)
        {
            var rt = (RectTransform)close;
            Undo.RecordObject(rt, "Close up");
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 8 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Shop done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Restyle Shop - Fixes")]
    static void Fixes()
    {
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite coin = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "icon_coin.png");
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (shop == null || shop.panel == null || tile == null) { Debug.LogWarning("Shop Fixes: missing shop or sprites"); return; }
        Transform panel = shop.panel.transform;

        Undo.SetCurrentGroupName("Restyle Shop - Fixes");
        int group = Undo.GetCurrentGroup();

        // 1. Token pill: separate background object behind the text
        if (shop.coinText != null)
        {
            Transform ct = shop.coinText.transform;
            Transform old = ct.Find("CoinIcon");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            Transform pt = panel.Find("TokenPill");
            GameObject pill = pt != null ? pt.gameObject : null;
            if (pill == null)
            {
                pill = new GameObject("TokenPill", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(pill, "Token pill");
                pill.transform.SetParent(panel, false);
            }
            pill.transform.SetSiblingIndex(ct.GetSiblingIndex());          // just behind the text
            Skin(pill.GetComponent<Image>(), tile, new Color(0.13f, 0.14f, 0.19f));
            pill.GetComponent<Image>().raycastTarget = false;
            Place((RectTransform)pill.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -48), new Vector2(56 * PX, 12 * PX));

            Transform ci = pill.transform.Find("CoinIcon");
            GameObject icon = ci != null ? ci.gameObject : null;
            if (icon == null)
            {
                icon = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(icon, "Coin icon");
                icon.transform.SetParent(pill.transform, false);
            }
            var ii = icon.GetComponent<Image>(); ii.sprite = coin; ii.preserveAspect = true; ii.raycastTarget = false;
            Place((RectTransform)icon.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3 * PX, 1 * PX), new Vector2(7 * PX, 7 * PX));

            var rt = (RectTransform)ct;
            Undo.RecordObject(rt, "Pill text");
            Place(rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -48), new Vector2(56 * PX, 12 * PX));
            Undo.RecordObject(shop.coinText, "Pill text");
            shop.coinText.enableWordWrapping = false;
            shop.coinText.alignment = TextAlignmentOptions.MidlineRight;
            shop.coinText.margin = new Vector4(11 * PX, 0, 3 * PX, 2 * PX);
            shop.coinText.enableAutoSizing = true; shop.coinText.fontSizeMin = 14; shop.coinText.fontSizeMax = 30;
            var oldImg = ct.GetComponent<Image>();
            if (oldImg != null) Undo.DestroyObjectImmediate(oldImg);
        }

        // 2. Loot Box: smaller + higher so it clears the tabs
        Transform loot = panel.Find("LootBoxBtn");
        if (loot != null)
            Place((RectTransform)loot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -48), new Vector2(40 * PX, 12 * PX));

        // 3. Corner icons back underneath every panel
        GameObject menuPanel = null;
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == "MainMenuPanel" && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) { menuPanel = t.gameObject; break; }
        if (menuPanel != null)
        {
            Transform parent = menuPanel.transform.parent;
            foreach (string n in new[] { "MenuCoinLabel", "GetTokensButton", "HowToPlayButton", "SettingsButton", "DailyBtn" })
            {
                Transform t = parent.Find(n);
                if (t == null) continue;
                Undo.SetSiblingIndex(t, menuPanel.transform.GetSiblingIndex() + 1, "Order " + n);
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Shop Fixes done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // Item cards: the name sat behind the BUY button. Shorter picture, name moved up
    // into the gap, one fixed font size for every name.
    [MenuItem("Tools/Restyle Shop - Fix Names")]
    static void FixNames()
    {
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        if (shop == null || shop.entryPrefab == null) { Debug.LogWarning("Fix Names: couldn't find the shop item template"); return; }
        Undo.SetCurrentGroupName("Restyle Shop - Fix Names");
        int group = Undo.GetCurrentGroup();
        GameObject row = shop.entryPrefab;

        Transform sw = row.transform.Find("Swatch");
        if (sw != null)
        {
            Undo.RecordObject(sw, "Picture");
            Place((RectTransform)sw, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -3 * PX), new Vector2(30 * PX, 35 * PX));
            var img = sw.GetComponent<Image>();
            if (img != null) { Undo.RecordObject(img, "Picture aspect"); img.preserveAspect = true; }
        }
        Transform nm = row.transform.Find("Name");
        if (nm != null)
        {
            Undo.RecordObject(nm, "Name");
            Place((RectTransform)nm, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -39 * PX), new Vector2(38 * PX, 7 * PX));
            var t = nm.GetComponent<TMP_Text>();
            if (t != null)
            {
                Undo.RecordObject(t, "Name text");
                t.enableAutoSizing = false; t.fontSize = 26;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.alignment = TextAlignmentOptions.Center;
            }
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Fix Names done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Restyle Shop - Close Lower")]
    static void CloseLower()
    {
        ShopUI shop = Object.FindObjectOfType<ShopUI>(true);
        Transform close = shop != null && shop.panel != null ? shop.panel.transform.Find("ShopCloseButton") : null;
        if (close == null) { Debug.LogWarning("Close Lower: couldn't find ShopCloseButton"); return; }
        var rt = (RectTransform)close;
        Undo.RecordObject(rt, "Close lower");
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 4 * PX);   // 32 units: just above the rim
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Close Lower done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Restyle Shop - Preview Art")]
    static void PreviewArt()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/ShopPreviews" });
        int n = 0;
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            n++;
        }
        Debug.Log("Preview Art: set up " + n + " pictures. Press Play and open the Shop.");
    }

    // ── helpers ──────────────────────────────────────────────────
    static Sprite Import(string name, Vector4 border)
    {
        string path = UI + name + ".png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.spriteBorder = border;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Skin(Image img, Sprite s, Color c)
    {
        if (img == null) return;
        Undo.RecordObject(img, "Skin");
        img.sprite = s;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = MULT;
        img.color = c;
    }

    static void Anchor(Transform t, Vector2 min, Vector2 max)
    {
        var rt = (RectTransform)t;
        Undo.RecordObject(rt, "Anchor");
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        Undo.RecordObject(rt, "Place");
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
        rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    static void Spacing(Transform t, float s)
    {
        var h = t.GetComponent<HorizontalLayoutGroup>();
        if (h != null) { Undo.RecordObject(h, "Tab spacing"); h.spacing = s; }
    }
}
#endif
