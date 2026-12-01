#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Credits
/// Centered card with the SKATE / THE CARD GAME logo and the credits.
/// The old CreditsText is hidden, not deleted. Recorded with Undo (Ctrl+Z).
/// </summary>
public static class CreditsRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    static readonly Color Gold = new Color(0.95f, 0.76f, 0.2f);
    static readonly Color Soft = new Color(0.75f, 0.77f, 0.83f);

    [MenuItem("Tools/Restyle Credits")]
    static void Restyle()
    {
        Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ui_card_bg.png");
        Sprite logo = Import("Assets/Sprites/Menu/title_logo.png");
        MenuManager mm = Object.FindObjectOfType<MenuManager>(true);
        if (card == null || logo == null || mm == null || mm.creditsPanel == null) { Debug.LogWarning("Restyle Credits: missing sprites or credits panel"); return; }
        Transform panel = mm.creditsPanel.transform;

        Undo.SetCurrentGroupName("Restyle Credits");
        int group = Undo.GetCurrentGroup();

        Transform title = panel.Find("CreditsTitle");
        if (title != null)
        {
            var rt = (RectTransform)title; Undo.RecordObject(rt, "Title");
            rt.anchorMin = new Vector2(0.15f, 0.885f); rt.anchorMax = new Vector2(0.85f, 0.985f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
        Transform oldText = panel.Find("CreditsText");
        if (oldText != null) { Undo.RecordObject(oldText.gameObject, "Hide old credits"); oldText.gameObject.SetActive(false); }

        Transform prev = panel.Find("CreditsCard");
        if (prev != null) Undo.DestroyObjectImmediate(prev.gameObject);

        // card: 130 x 82 art px, centered, 2.5 px above the middle
        GameObject c = New("CreditsCard", panel, true);
        var ci = c.GetComponent<Image>();
        ci.sprite = card; ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = MULT; ci.color = Color.white; ci.raycastTarget = false;
        var crt = (RectTransform)c.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f); crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(130 * PX, 82 * PX); crt.anchoredPosition = new Vector2(0, 2.5f * PX);

        GameObject l = New("Logo", c.transform, true);
        var li = l.GetComponent<Image>(); li.sprite = logo; li.preserveAspect = true; li.raycastTarget = false;
        Top(l, 3, 54, 30);

        Line(c, "Head1", "DESIGN, ART & CODE",   Gold,        30, 37, 5);
        Line(c, "Name1", "Samantha Durfee",      Color.white, 42, 42, 7);
        Line(c, "Head2", "MADE WITH",            Gold,        30, 50, 5);
        Line(c, "Name2", "Unity",                Color.white, 42, 55, 7);
        Line(c, "Head3", "SCHOOL",               Gold,        30, 63, 5);
        Line(c, "Name3", "Full Sail University", Color.white, 42, 68, 7);
        Line(c, "Thanks", "Thanks for playing!", Soft,        28, 76, 5);

        Transform back = panel.Find("BackButton");
        if (back != null)
        {
            var rt = (RectTransform)back; Undo.RecordObject(rt, "Back");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
            back.SetAsLastSibling();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Credits done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static void Line(GameObject parent, string name, string text, Color color, float size, float y, float h)
    {
        GameObject g = New(name, parent.transform, false);
        var t = g.AddComponent<TextMeshProUGUI>();
        t.text = text; t.color = color; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.enableAutoSizing = false; t.fontSize = size; t.fontStyle = FontStyles.Bold;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        Top(g, y, 126, h);
    }
    static void Top(GameObject g, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(0, -y * PX);
    }
    static GameObject New(string name, Transform parent, bool withImage)
    {
        GameObject g = withImage ? new GameObject(name, typeof(RectTransform), typeof(Image)) : new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(g, "Create " + name);
        g.transform.SetParent(parent, false);
        return g;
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
