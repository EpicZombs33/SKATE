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
