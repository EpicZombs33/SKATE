#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle How To Play
/// Replaces the long text with 7 tabbed pages (Goal, Your Turn, Tricks, Obstacles,
/// Recovery, Specials, Power-Ups) using the real card art. The old scroll text is hidden, not deleted.
/// All positions are measured from the middle of the screen so it stays centered.
/// Recorded with Undo (Ctrl+Z).
/// </summary>
public static class HowToPlayRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/", ART = "Assets/Sprites/HowToPlay/";
    static readonly Color Gold = new Color(0.95f, 0.76f, 0.2f);
    static readonly Color Soft = new Color(0.75f, 0.77f, 0.83f);

    // Pane: 160 x 80 art pixels; its center sits 26 px right of and 5.5 px above screen center.
    const float PaneW = 160, PaneH = 80, PaneX = 26, PaneY = 5.5f;

    static Sprite tile, card;

    [MenuItem("Tools/Restyle How To Play")]
    static void Restyle()
    {
        tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        card = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        if (tile == null || card == null) { Debug.LogWarning("Restyle How To Play: missing UI sprites"); return; }

        GameObject panel = FindPanel();
        if (panel == null) { Debug.LogWarning("Restyle How To Play: couldn't find the panel HOW TO PLAY opens"); return; }

        Undo.SetCurrentGroupName("Restyle How To Play");
        int group = Undo.GetCurrentGroup();

        // hide the old long text
        Transform oldScroll = panel.transform.Find("ScrollView");
        if (oldScroll != null) { Undo.RecordObject(oldScroll.gameObject, "Hide old text"); oldScroll.gameObject.SetActive(false); }

        Transform title = panel.transform.Find("HtpTitle");
        if (title != null)
        {
            var rt = (RectTransform)title; Undo.RecordObject(rt, "Title");
            rt.anchorMin = new Vector2(0.15f, 0.885f); rt.anchorMax = new Vector2(0.85f, 0.985f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        // remove a previous build so the tool can be run again
        Transform old = panel.transform.Find("HtpBody");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject body = New("HtpBody", panel.transform, false);
        Stretch(body);

        var tabsComp = panel.GetComponent<HowToPlayTabs>();
        if (tabsComp == null) tabsComp = Undo.AddComponent<HowToPlayTabs>(panel);
        Undo.RecordObject(tabsComp, "Tabs");

        string[] names = { "GOAL", "YOUR TURN", "TRICKS", "OBSTACLES", "RECOVERY", "SPECIALS", "POWER-UPS" };
        var tabs = new Button[names.Length];
        var pages = new GameObject[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            // tab: 46 x 11 px, left column (x from 14 to 60 px on a 240 px screen)
            GameObject tb = New("Tab" + i, body.transform, true);
            Skin(tb.GetComponent<Image>(), tile, new Color(0.17f, 0.19f, 0.25f));
            Mid(tb, -83, 67.5f - (22 + 14 * i) - 5.5f, 46, 11);
            var btn = tb.AddComponent<Button>();
            UnityEventTools.AddIntPersistentListener(btn.onClick, new UnityAction<int>(tabsComp.Show), i);
            Text(tb.transform, "Label", names[i], TextAlignmentOptions.Center, Color.white, 48, 48, 0, 0, 46, 11, 2);
            tabs[i] = btn;

            // page = pane background + content
            GameObject page = New("Page" + i, body.transform, true);
            Skin(page.GetComponent<Image>(), card, Color.white);
            Mid(page, PaneX, PaneY, PaneW, PaneH);
            pages[i] = page;
        }
        tabsComp.tabs = tabs;
        tabsComp.pages = pages;

        // ── page content (pane coordinates: px from the pane's top-left) ──
        Header(pages[0], "GOAL", "Be the last skater rolling.");
        Body(pages[0], "Miss a trick and you take a letter.\nSpell <b>S-K-A-T-E</b> and you're out!\nOutlast everyone to win and earn <b>Skate Tokens</b> to spend in the Shop.", 6, 19, 148, 27);
        string[] L = { "S", "K", "A", "T", "E" };
        for (int k = 0; k < 5; k++) Pic(pages[0], "letter_" + L[k], 7 + k * 30, 50, 27, 17);

        Header(pages[1], "YOUR TURN", "Three steps, every turn.");
        Body(pages[1], "<b><color=#F2C232>1</color></b>  Drag a card onto the discard pile to play it, or tap <b>TAKE LETTER</b>.\n\n<b><color=#F2C232>2</color></b>  If a trick is active, match it (or play a Wildcard). Otherwise take a letter.\n\n<b><color=#F2C232>3</color></b>  Tap the draw pile to fill your hand back up, then press <b>END TURN</b>.", 8, 20, 144, 56);

        Header(pages[2], "TRICKS", "Ollie, Kickflip, grinds and more.");
        Body(pages[2], "Play a trick and the next players must play the <b>SAME</b> trick or take a letter.\n\n<b><color=#F2C232>Wildcard</color></b>: lead it and YOU call the trick everyone has to match. Played against a trick, it matches anything.\n\nDraw pile empty? The discard pile gets shuffled back in.", 8, 20, 144, 56);

        Header(pages[3], "OBSTACLES", "Play one on the next player. Each hits differently.");
        Side(pages[3], "Police",         "Police",          "Blocked. Counter: Break the Law", 8, 18);
        Side(pages[3], "WorkZone",       "Work Zone",       "Blocked. Play a Special or pass",        84, 18);
        Side(pages[3], "Gravel",         "Gravel",          "Wipe out and take a letter",             8, 37);
        Side(pages[3], "GrannyCrossing", "Granny Crossing", "Lose your whole turn",                   84, 37);
        Side(pages[3], "GroceryCart",    "Grocery Cart",    "Blocks the next TWO players",            46, 56);

        Header(pages[4], "RECOVERY", "Remove your letters. Needs the matching trick in your hand.");
        Stack(pages[4], "Bandage",     "Bandage",       "+1  Needs Ollie",        5, 18);
        Stack(pages[4], "DuctTape",    "Duct Tape",     "+1  Needs Pop-Shove-It", 55, 18);
        Stack(pages[4], "IcePack",     "Ice Pack",      "+1  Needs Noseslide",    105, 18);
        Stack(pages[4], "SuperGlue",   "Super Glue",    "+1  Needs Tail Grab",    5, 48);
        Stack(pages[4], "MedicSpray",  "Medic Spray",   "+2  Needs Impossible",   55, 48);
        Stack(pages[4], "FirstAidKit", "First Aid Kit", "+2  Needs 50-50 Grind",  105, 48);

        Header(pages[5], "SPECIALS", "You get 2 at the start (3 in a 1v1). They never refill.");
        Stack(pages[5], "SafeCard",    "Safe Card",     "Cancel an active trick",   5, 24, 37, 14);
        Stack(pages[5], "BreaktheLaw", "Break the Law", "Beat a Police block",      43, 24, 37, 14);
        Stack(pages[5], "Recover3",    "Recover 3",     "Remove 3 letters",         81, 24, 37, 14);
        Stack(pages[5], "Swap",        "Swap",          "Trade hands with a random opponent", 119, 24, 37, 14);

        Header(pages[6], "POWER-UPS", "Buy them in the Shop. Use 1 per turn from the POWER-UPS button.");
        const string PU = "Assets/Resources/ShopPreviews/";
        StackAt(pages[6], PU + "pu_draw.png",   "Extra Draw",    "Draw 1 bonus card",         5, 18);
        StackAt(pages[6], PU + "pu_reroll.png", "Hand Reroll",   "Fresh hand (2 per game)",   55, 18);
        StackAt(pages[6], PU + "pu_peek.png",   "Peek",          "See a rival's hand",        105, 18);
        StackAt(pages[6], PU + "pu_skip.png",   "Skip Turn",     "Skip next player (2/game)", 5, 48);
        StackAt(pages[6], PU + "pu_shield.png", "Letter Shield", "Block a letter (2/game)",   55, 48);
        StackAt(pages[6], PU + "pu_hand.png",   "Big Hand",      "Hold 6 cards (1/game)",     105, 48);

        // CLOSE above the rim
        Transform close = panel.transform.Find("HtpCloseButton");
        if (close != null)
        {
            var rt = (RectTransform)close; Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
            close.SetAsLastSibling();
        }

        tabsComp.Show(0);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle How To Play done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── page pieces ─────────────────────────────────────────────
    static void Header(GameObject page, string title, string sub)
    {
        Text(page.transform, "Header", title, TextAlignmentOptions.Center, Gold, 64, 64, 0, 3, PaneW, 8, 0);
        Text(page.transform, "Sub", sub, TextAlignmentOptions.Center, Soft, 36, 36, 0, 11, PaneW - 8, 6, 0, true);
    }
    static void Body(GameObject page, string text, float x, float y, float w, float h)
    {
        var t = Text(page.transform, "Body", text, TextAlignmentOptions.TopLeft, Color.white, 42, 42, x, y, w, h, 0, false, true);
        t.lineSpacing = 0;
    }
    // art on the left, name + description on the right (72 px wide entry)
    static void Side(GameObject page, string art, string name, string desc, float x, float y)
    {
        Pic(page, art, x, y, 32, 20);
        Text(page.transform, name + "Name", name, TextAlignmentOptions.TopLeft, Color.white, 34, 34, x + 35, y + 1, 37, 6, 0, false, true);
        Text(page.transform, name + "Desc", desc, TextAlignmentOptions.TopLeft, Soft, 28, 28, x + 35, y + 7, 37, 12, 0, false, true);
    }
    // art on top, name + description underneath
    static void Stack(GameObject page, string art, string name, string desc, float x, float y, float w = 50, float descH = 6)
    {
        Pic(page, art, x + (w - 28) / 2, y, 28, 17);
        Text(page.transform, name + "Name", name, TextAlignmentOptions.Top, Color.white, 34, 34, x, y + 18, w, 5, 0, false, true);
        Text(page.transform, name + "Desc", desc, TextAlignmentOptions.Top, Soft, 28, 28, x, y + 23, w, descH, 0, false, true);
    }
    // like Stack, but the art comes from a full asset path (power-up shop art)
    static void StackAt(GameObject page, string path, string name, string desc, float x, float y, float w = 50, float descH = 6)
    {
        Sprite s = Import(path);
        GameObject g = New(name.Replace(" ", "") + "Art", page.transform, true);
        var img = g.GetComponent<Image>(); img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
        In(g, x + (w - 28) / 2, y, 28, 17);
        Text(page.transform, name + "Name", name, TextAlignmentOptions.Top, Color.white, 34, 34, x, y + 18, w, 5, 0, false, true);
        Text(page.transform, name + "Desc", desc, TextAlignmentOptions.Top, Soft, 28, 28, x, y + 23, w, descH, 0, false, true);
    }

    static void Pic(GameObject page, string file, float x, float y, float w, float h)
    {
        Sprite s = Import(ART + file + ".png");
        GameObject g = New(file + "Art", page.transform, true);
        var img = g.GetComponent<Image>(); img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
        In(g, x, y, w, h);
    }

    // Text box in pane coordinates. center=true: x is ignored and the box is centered.
    static TMP_Text Text(Transform parent, string name, string text, TextAlignmentOptions a, Color c,
                         float min, float max, float x, float y, float w, float h, float bottomMargin,
                         bool center = false, bool wrap = false)
    {
        GameObject g = New(name, parent, false);
        var t = g.AddComponent<TextMeshProUGUI>();
        t.text = text; t.alignment = a; t.color = c; t.raycastTarget = false;
        t.enableAutoSizing = false; t.fontSize = max;   // one fixed size per kind of text
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.margin = new Vector4(0, 0, 0, bottomMargin * PX);
        var rt = (RectTransform)g.transform;
        if (parent.GetComponent<Button>() != null)
        {   // a tab label fills its tab
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
        else if (center || w >= PaneW - 8)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(0, -y * PX);
        }
        else In(g, x, y, w, h);
        return t;
    }

    // ── layout helpers ──────────────────────────────────────────
    static GameObject New(string name, Transform parent, bool withImage)
    {
        GameObject g = withImage ? new GameObject(name, typeof(RectTransform), typeof(Image)) : new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(g, "Create " + name);
        g.transform.SetParent(parent, false);
        return g;
    }
    static void Stretch(GameObject g)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
    // centered on the screen: offsets from the middle in art px (y up = positive)
    static void Mid(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, y * PX);
    }
    // inside a pane: from its top-left in art px
    static void In(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, -y * PX);
    }
    static void Skin(Image img, Sprite s, Color c)
    {
        img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT; img.color = c;
    }
    static Sprite Import(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("How To Play: missing " + path); return null; }
        if (imp.textureType != TextureImporterType.Sprite || imp.filterMode != FilterMode.Point)
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static GameObject FindPanel()
    {
        // the panel the HOW TO PLAY button actually opens
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name != "HowToPlayButton" || EditorUtility.IsPersistent(t) || !t.gameObject.scene.IsValid()) continue;
            var b = t.GetComponent<Button>();
            if (b == null) continue;
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentTarget(i) is GameObject go && go.name == "HowToPlayPanel") return go;
        }
        return null;
    }
}
#endif
