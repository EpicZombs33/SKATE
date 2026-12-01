#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Achievements
/// Pixel rows with medals, a gold progress bar, and CLOSE lifted off the rim.
/// AchievementListUI.cs fills the medals / tags / progress each time it opens.
/// Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class AchievementsRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/";

    [MenuItem("Tools/Restyle Achievements")]
    static void Restyle()
    {
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite gold = Import(UI + "icon_medal_gold.png");
        Sprite gray = Import(UI + "icon_medal_locked.png");
        if (tile == null || gold == null || gray == null) { Debug.LogWarning("Restyle Achievements: missing sprites in " + UI); return; }

        AchievementListUI ui = Object.FindObjectOfType<AchievementListUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Restyle Achievements: no AchievementListUI found"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Achievements");
        int group = Undo.GetCurrentGroup();

        Undo.RecordObject(ui, "Achievements style");
        ui.medalUnlocked = gold;
        ui.medalLocked = gray;
        ui.unlockedColor = Color.white;
        ui.lockedColor = new Color(0.75f, 0.77f, 0.83f);

        // ── title + counter ─────────────────────────────────────
        Transform title = panel.Find("HeaderText");
        if (title != null) Anchor(title, new Vector2(0.2f, 0.87f), new Vector2(0.8f, 0.97f));
        if (ui.headerText != null)
        {
            Place(ui.headerText.gameObject, new Vector2(0.5f, 1), new Vector2(0, -29 * PX), new Vector2(120 * PX, 7 * PX));
            Undo.RecordObject(ui.headerText, "Counter");
            ui.headerText.color = new Color(0.95f, 0.76f, 0.2f);
            ui.headerText.alignment = TextAlignmentOptions.Center;
        }

        // ── progress bar ────────────────────────────────────────
        GameObject bar = Child(panel, "ProgressBar");
        Skin(bar.GetComponent<Image>(), tile, new Color(0.08f, 0.09f, 0.12f));
        Place(bar, new Vector2(0.5f, 1), new Vector2(0, -21 * PX), new Vector2(120 * PX, 7 * PX));
        GameObject fill = Child(bar.transform, "Fill");
        var fi = fill.GetComponent<Image>();
        fi.sprite = tile; fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal;
        fi.fillOrigin = 0; fi.color = new Color(0.95f, 0.76f, 0.2f); fi.raycastTarget = false; fi.fillAmount = 0.05f;
        var frt = (RectTransform)fill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(1 * PX, 2 * PX); frt.offsetMax = new Vector2(-1 * PX, -1 * PX);
        ui.progressFill = fi;

        // ── scroll area ─────────────────────────────────────────
        Transform scroll = panel.Find("ScrollView");
        if (scroll != null)
        {
            Anchor(scroll, new Vector2(0.092f, 0.20f), new Vector2(0.925f, 0.72f));
            var sImg = scroll.GetComponent<Image>();
            if (sImg != null) { Undo.RecordObject(sImg, "Scroll bg"); sImg.color = new Color(0, 0, 0, 0); }
        }
        if (ui.contentParent != null)
        {
            var vlg = ui.contentParent.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                Undo.RecordObject(vlg, "Rows");
                vlg.spacing = 2 * PX; vlg.padding = new RectOffset(0, 2 * (int)PX, 0, 0);
                vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            }
        }

        // ── row template ────────────────────────────────────────
        if (ui.entryPrefab != null)
        {
            GameObject row = ui.entryPrefab;
            foreach (var lg in row.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
            Skin(row.GetComponent<Image>(), tile, new Color(0.13f, 0.14f, 0.19f));
            var le = row.GetComponent<LayoutElement>(); if (le == null) le = Undo.AddComponent<LayoutElement>(row);
            Undo.RecordObject(le, "Row size"); le.minHeight = le.preferredHeight = 13 * PX;

            GameObject medal = Child(row.transform, "Medal");
            var mi = medal.GetComponent<Image>(); mi.sprite = gray; mi.preserveAspect = true; mi.raycastTarget = false;
            PlaceLeft(medal, new Vector2(0, 0.5f), new Vector2(3 * PX, 1 * PX), new Vector2(11 * PX, 13 * PX));

            Transform t = row.transform.Find("Title");
            if (t != null)
            {
                Stretch(t, new Vector2(0, 0.5f), new Vector2(0.75f, 1f), new Vector2(17 * PX, 0), new Vector2(0, -1 * PX));
                Text(t, TextAlignmentOptions.BottomLeft, 18, 34);
            }
            Transform d = row.transform.Find("Desc");
            if (d != null)
            {
                Stretch(d, new Vector2(0, 0f), new Vector2(0.75f, 0.5f), new Vector2(17 * PX, 2 * PX), new Vector2(0, 0));
                Text(d, TextAlignmentOptions.TopLeft, 12, 24);
            }

            GameObject tag = Child(row.transform, "StatusTile");
            Skin(tag.GetComponent<Image>(), tile, new Color(0.23f, 0.24f, 0.31f));
            tag.GetComponent<Image>().raycastTarget = false;
            var trt = (RectTransform)tag.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(1, 0.5f); trt.pivot = new Vector2(1, 0.5f);
            trt.sizeDelta = new Vector2(30 * PX, 9 * PX); trt.anchoredPosition = new Vector2(-3 * PX, 1 * PX);

            Transform s = row.transform.Find("Status");
            if (s != null)
            {
                Undo.SetTransformParent(s, tag.transform, "Status into tag");
                Stretch(s, Vector2.zero, Vector2.one, new Vector2(0, 2 * PX), Vector2.zero);
                Text(s, TextAlignmentOptions.Center, 10, 22);
            }
        }

        // ── CLOSE above the rim ─────────────────────────────────
        Transform close = panel.Find("CloseButton");
        if (close != null)
        {
            var rt = (RectTransform)close;
            Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Achievements done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── helpers ─────────────────────────────────────────────────
    static GameObject Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) return t.gameObject;
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(g, "Create " + name);
        g.transform.SetParent(parent, false);
        return g;
    }
    static void Skin(Image img, Sprite s, Color c)
    {
        if (img == null) return;
        Undo.RecordObject(img, "Skin");
        img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT; img.color = c;
    }
    static void Place(GameObject g, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.sizeDelta = size; rt.anchoredPosition = pos;
    }
    static void PlaceLeft(GameObject g, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos;
    }
    static void Anchor(Transform t, Vector2 min, Vector2 max)
    {
        var rt = (RectTransform)t; Undo.RecordObject(rt, "Anchor");
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
    static void Stretch(Transform t, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        var rt = (RectTransform)t; Undo.RecordObject(rt, "Stretch");
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offMin; rt.offsetMax = offMax;
    }
    static void Text(Transform t, TextAlignmentOptions align, float min, float max)
    {
        var tmp = t.GetComponent<TMP_Text>(); if (tmp == null) return;
        Undo.RecordObject(tmp, "Text");
        tmp.alignment = align; tmp.enableAutoSizing = true; tmp.fontSizeMin = min; tmp.fontSizeMax = max;
    }
    static Sprite Import(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
