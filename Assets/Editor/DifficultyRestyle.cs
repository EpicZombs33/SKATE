#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Difficulty
/// Turns the EASY / MEDIUM / HARD buttons into three side-by-side cards with a
/// skater avatar, a description, and a colored name tile. The whole card is the
/// button, so the existing OnClick wiring (PlayEasy / PlayMedium / PlayHard) is kept.
/// Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class DifficultyRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/", AV = "Assets/Sprites/Avatars/";

    [MenuItem("Tools/Restyle Difficulty")]
    static void Restyle()
    {
        Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        if (card == null || tile == null) { Debug.LogWarning("Restyle Difficulty: run Tools > Restyle Shop first (it sets up the UI sprites)."); return; }

        GameObject panel = Find("DifficultyPanel");
        if (panel == null) { Debug.LogWarning("Restyle Difficulty: no DifficultyPanel"); return; }

        Undo.SetCurrentGroupName("Restyle Difficulty");
        int group = Undo.GetCurrentGroup();

        // ── Button group: vertical column -> horizontal row ─────
        Transform grp = panel.transform.Find("DifficultyButtons");
        if (grp != null)
        {
            var vlg = grp.GetComponent<VerticalLayoutGroup>(); if (vlg != null) Undo.DestroyObjectImmediate(vlg);
            var csf = grp.GetComponent<ContentSizeFitter>();  if (csf != null) Undo.DestroyObjectImmediate(csf);
            var hlg = grp.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = Undo.AddComponent<HorizontalLayoutGroup>(grp.gameObject);
            hlg.spacing = 6 * PX; hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            var rt = (RectTransform)grp;
            Undo.RecordObject(rt, "Group");
            rt.anchorMin = new Vector2(0.125f, 0.23f); rt.anchorMax = new Vector2(0.875f, 0.793f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        MakeCard(panel, "EasyButton",   "EASY",   "AI plays loosely,\nrarely blocks", "avatar_beanie", new Color(0.18f, 0.62f, 0.28f), card, tile);
        MakeCard(panel, "MediumButton", "MEDIUM", "A balanced\nchallenge",           "avatar_helmet", new Color(0.85f, 0.63f, 0.12f), card, tile);
        MakeCard(panel, "HardButton",   "HARD",   "Smart, ruthless\nAI",             "avatar_mohawk", new Color(0.72f, 0.16f, 0.16f), card, tile);

        // ── BACK: just above the orange rim ─────────────────────
        Transform back = panel.transform.Find("DifficultyBackButton");
        if (back != null)
        {
            var rt = (RectTransform)back;
            Undo.RecordObject(rt, "Back");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Difficulty done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void MakeCard(GameObject panel, string btnName, string title, string desc, string avatar, Color color, Sprite card, Sprite tile)
    {
        Transform bt = null;
        foreach (var t in panel.GetComponentsInChildren<Transform>(true)) if (t.name == btnName) { bt = t; break; }
        if (bt == null) { Debug.LogWarning("Restyle Difficulty: couldn't find " + btnName); return; }
        GameObject go = bt.gameObject;

        // card background + size
        var img = go.GetComponent<Image>();
        Undo.RecordObject(img, "Card");
        img.sprite = card; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT; img.color = Color.white;
        var le = go.GetComponent<LayoutElement>(); if (le == null) le = Undo.AddComponent<LayoutElement>(go);
        Undo.RecordObject(le, "Card size");
        le.minWidth = le.preferredWidth = 56 * PX; le.minHeight = le.preferredHeight = 76 * PX;
        var btn = go.GetComponent<Button>();
        if (btn != null)
        {
            Undo.RecordObject(btn, "Card tint");
            var cb = btn.colors; cb.normalColor = Color.white; cb.selectedColor = Color.white;
            cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f); cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            btn.colors = cb;
        }

        // avatar
        Sprite av = Import(AV + avatar + ".png");
        GameObject a = Child(go, "Avatar");
        var ai = a.GetComponent<Image>(); ai.sprite = av; ai.preserveAspect = true; ai.raycastTarget = false;
        Place(a, new Vector2(0.5f, 1), new Vector2(0, -4 * PX), new Vector2(40 * PX, 40 * PX));

        // description
        GameObject d = Child(go, "Desc", false);
        var dt = d.GetComponent<TextMeshProUGUI>(); if (dt == null) dt = d.AddComponent<TextMeshProUGUI>();
        dt.text = desc; dt.alignment = TextAlignmentOptions.Center; dt.color = new Color(0.78f, 0.80f, 0.86f);
        dt.enableAutoSizing = true; dt.fontSizeMin = 14; dt.fontSizeMax = 26; dt.raycastTarget = false;
        Place(d, new Vector2(0.5f, 1), new Vector2(0, -45 * PX), new Vector2(52 * PX, 12 * PX));

        // colored name tile
        GameObject n = Child(go, "NameTile");
        var ni = n.GetComponent<Image>(); ni.sprite = tile; ni.type = Image.Type.Sliced; ni.pixelsPerUnitMultiplier = MULT; ni.color = color; ni.raycastTarget = false;
        Place(n, new Vector2(0.5f, 0), new Vector2(0, 4 * PX), new Vector2(48 * PX, 14 * PX));

        // the existing label becomes the name on the tile (drawn on top)
        var label = go.transform.Find("Label");
        if (label != null)
        {
            var lt = label.GetComponent<TMP_Text>();
            Undo.RecordObject(lt, "Label");
            lt.text = title; lt.enableAutoSizing = true; lt.fontSizeMin = 18; lt.fontSizeMax = 40;
            lt.alignment = TextAlignmentOptions.Center; lt.color = Color.white;
            var lrt = (RectTransform)label;
            Undo.RecordObject(lrt, "Label pos");
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0); lrt.pivot = new Vector2(0.5f, 0);
            lrt.sizeDelta = new Vector2(48 * PX, 12 * PX); lrt.anchoredPosition = new Vector2(0, 6 * PX);
            label.SetAsLastSibling();
        }
    }

    // ── helpers ─────────────────────────────────────────────────
    static GameObject Child(GameObject parent, string name, bool withImage = true)
    {
        Transform t = parent.transform.Find(name);
        if (t != null) return t.gameObject;
        GameObject g = withImage ? new GameObject(name, typeof(RectTransform), typeof(Image))
                                 : new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(g, "Create " + name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    static void Place(GameObject g, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
        rt.sizeDelta = size; rt.anchoredPosition = pos;
    }

    static Sprite Import(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Missing " + path); return null; }
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false; imp.SaveAndReimport();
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
