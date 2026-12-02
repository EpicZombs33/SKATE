using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Tools > Feedback Button - Add To This Scene
/// Saves a real FEEDBACK button in the open scene, styled like the buttons next to it:
///   MainMenu — right of the "?" button, same height, same tile.
///   Game     — in the pause menu, centered at the bottom (and removes the old one on the table).
/// Panels (Shop, Settings, pause menu, results) cover it on their own, like the other buttons.
/// Safe to re-run.
/// </summary>
public static class FeedbackButtonSetup
{
    [MenuItem("Tools/Feedback Button - Add To This Scene")]
    static void Add()
    {
        string scene = EditorSceneManager.GetActiveScene().name;
        bool menu = scene == "MainMenu";
        GameObject template = Find(menu ? "HowToPlayButton" : "PauseButton");   // tile art comes from here
        if (template == null) { Debug.LogWarning("Feedback Button: open the MainMenu or Game scene (couldn't find " + (menu ? "HowToPlayButton" : "PauseButton") + ")"); return; }
        GameObject note = menu ? null : Find("QuitNote");                     // in a game it goes in the pause menu, under this note
        if (!menu && note == null) { Debug.LogWarning("Feedback Button: couldn't find the pause menu's QuitNote — run Tools > Game Screen - 2 Pause Menu first"); return; }

        Undo.SetCurrentGroupName("Feedback Button");
        int group = Undo.GetCurrentGroup();

        // in a game: remove the one that used to sit on the table under the pause button
        if (!menu)
        {
            Transform onTable = template.transform.parent.Find("FeedbackButton");
            if (onTable != null) Undo.DestroyObjectImmediate(onTable.gameObject);
        }

        Transform parent = menu ? template.transform.parent : note.transform.parent;
        Transform existing = parent.Find("FeedbackButton");
        GameObject b;
        if (existing != null) b = existing.gameObject;
        else
        {
            b = new GameObject("FeedbackButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(FeedbackButtonUI));
            Undo.RegisterCreatedObjectUndo(b, "Feedback button");
            b.transform.SetParent(parent, false);
        }
        if (menu) Undo.SetSiblingIndex(b.transform, template.transform.GetSiblingIndex() + 1, "Order");   // same layer as its neighbour
        else Undo.SetSiblingIndex(b.transform, parent.childCount - 1, "Order");

        // tile art: copy a plain gray tile exactly (main menu: the settings gear button; game: the pause button)
        GameObject art = menu ? (Find("SettingsButton") ?? template) : template;
        var ti = art.GetComponent<Image>();
        var img = b.GetComponent<Image>(); Undo.RecordObject(img, "Art");
        if (ti != null)
        {
            img.sprite = ti.sprite; img.type = ti.type; img.pixelsPerUnitMultiplier = ti.pixelsPerUnitMultiplier;
            img.color = ti.color; img.material = ti.material;
        }
        else img.color = new Color(0.23f, 0.24f, 0.31f);
        if (menu)
        {
            // plain gray tile made from the gear button's art (gear removed), so FEEDBACK matches it
            const string tilePath = "Assets/Sprites/Buttons/btn_feedback_tile.png";
            var imp = AssetImporter.GetAtPath(tilePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.SaveAndReimport();
                var tile = AssetDatabase.LoadAssetAtPath<Sprite>(tilePath);
                if (tile != null) { img.sprite = tile; img.type = Image.Type.Simple; img.preserveAspect = false; }
            }
            else Debug.LogWarning("Feedback Button: missing " + tilePath);
        }
        var tb = art.GetComponent<Button>();
        var btn = b.GetComponent<Button>(); Undo.RecordObject(btn, "Button");
        if (tb != null) btn.colors = tb.colors;
        var ui = b.GetComponent<FeedbackButtonUI>();
        if (ui == null) ui = Undo.AddComponent<FeedbackButtonUI>(b);
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, i);
        UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, ui.Open);

        // size + place
        var trt = (RectTransform)template.transform; var rt = (RectTransform)b.transform;
        Undo.RecordObject(rt, "Place");
        rt.anchorMin = trt.anchorMin; rt.anchorMax = trt.anchorMax; rt.pivot = trt.pivot;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
        float th = trt.rect.height, tw = trt.rect.width;
        if (menu)
        {
            // right of "?", same height, wide enough for the tile art
            float w = Mathf.Round(th * 53f / 24f);   // tile art is 53x24 px, keep pixels square
            rt.sizeDelta = new Vector2(w, th);
            float x = trt.anchoredPosition.x + tw * (1f - trt.pivot.x) + 16f + w * rt.pivot.x;
            rt.anchoredPosition = new Vector2(x, trt.anchoredPosition.y);
        }
        else
        {
            // pause menu: centered at the bottom, under "Quitting ends this game" (art px x8)
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(40 * 8, 10 * 8);
            rt.anchoredPosition = new Vector2(0, -54 * 8);
        }

        // label in the game's button font (copied from PLAY / END TURN)
        Transform lt = b.transform.Find("Label");
        TMP_Text label;
        if (lt == null)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(go, "Label");
            go.transform.SetParent(b.transform, false);
            label = go.GetComponent<TMP_Text>();
        }
        else label = lt.GetComponent<TMP_Text>();
        Undo.RecordObject(label, "Label");
        TMP_Text src = FindLabel(menu ? new[] { "PLAY", "SHOP", "ACHIEVEMENTS" } : new[] { "RESUME", "QUIT", "END TURN" });
        if (src != null) { label.font = src.font; label.fontSharedMaterial = src.fontSharedMaterial; label.fontStyle = src.fontStyle; }
        label.text = "FEEDBACK"; label.color = Color.white; label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center; label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true; label.fontSizeMax = 34; label.fontSizeMin = 20; label.fontSize = 34;
        label.margin = new Vector4(12, 0, 12, 0);
        var lrt = label.rectTransform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("FEEDBACK button saved in the " + scene + " scene. Press Ctrl+S to save.");
    }

    static GameObject Find(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && !EditorUtility.IsPersistent(t) && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    static TMP_Text FindLabel(string[] texts)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (EditorUtility.IsPersistent(t) || !t.gameObject.scene.IsValid() || t.font == null) continue;
            if (string.IsNullOrEmpty(t.text)) continue;   // skip empty texts
            string s = t.text.Trim().ToUpper();
            foreach (var x in texts) if (s == x) return t;
        }
        return null;
    }
}
