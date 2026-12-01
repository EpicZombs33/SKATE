#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Loot Box
/// Chest with a gold glow, odds text, gold OPEN tile with the cost, balance pill,
/// CLOSE above the rim. Everything measured from the middle of the screen.
/// Recorded with Undo (Ctrl+Z).
/// </summary>
public static class LootBoxRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/";

    [MenuItem("Tools/Restyle Loot Box")]
    static void Restyle()
    {
        Sprite tile  = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite coin  = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "icon_coin.png");
        Sprite chest = Import(UI + "icon_chest.png");
        Sprite glow  = Import(UI + "chest_glow.png");
        LootBoxUI ui = Object.FindObjectOfType<LootBoxUI>(true);
        if (tile == null || coin == null || chest == null || glow == null || ui == null || ui.panel == null)
        { Debug.LogWarning("Restyle Loot Box: missing sprites or LootBoxUI"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Loot Box");
        int group = Undo.GetCurrentGroup();

        // full-screen panel (the orange frame comes from the Panels tool)
        var prt = (RectTransform)panel; Undo.RecordObject(prt, "Panel");
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

        Transform title = panel.Find("Title");
        if (title != null)
        {
            var rt = (RectTransform)title; Undo.RecordObject(rt, "Title");
            rt.anchorMin = new Vector2(0.15f, 0.885f); rt.anchorMax = new Vector2(0.85f, 0.985f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = title.GetComponent<TMP_Text>(); if (t != null) { Undo.RecordObject(t, "Title"); t.color = Color.white; }
        }

        // glow + chest + prize spot (all the same center)
        GameObject g = Child(panel, "ChestGlow", true);
        var gi = g.GetComponent<Image>(); gi.sprite = glow; gi.preserveAspect = true; gi.raycastTarget = false;
        Mid(g, 0, 20.5f, 100, 56);
        GameObject c = Child(panel, "Chest", true);
        var cim = c.GetComponent<Image>(); cim.sprite = chest; cim.preserveAspect = true; cim.raycastTarget = false;
        Mid(c, 0, 20.5f, 40, 34);
        if (ui.colorSwatch != null) Mid(ui.colorSwatch.gameObject, 0, 20.5f, 34, 34);
        Undo.RecordObject(ui, "Loot style");
        ui.chestImage = cim;

        // text under the chest (odds before opening, prize + odds after)
        if (ui.costLabel != null)   { Mid(ui.costLabel.gameObject, 0, -6.5f, 170, 13);   Txt(ui.costLabel, 34); }
        if (ui.resultLabel != null) { Mid(ui.resultLabel.gameObject, 0, -6.5f, 170, 13); Txt(ui.resultLabel, 34); }

        // gold OPEN tile with the cost
        if (ui.openButton != null)
        {
            GameObject ob = ui.openButton.gameObject;
            var img = ob.GetComponent<Image>();
            Undo.RecordObject(img, "Open art");
            img.sprite = tile; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = MULT;
            img.color = new Color(0.85f, 0.63f, 0.12f);
            var cb = ui.openButton.colors; Undo.RecordObject(ui.openButton, "Open tint");
            cb.normalColor = Color.white; cb.selectedColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f); cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f);
            ui.openButton.colors = cb;
            Mid(ob, 0, -24.5f, 60, 17);

            foreach (var t in ob.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.transform.parent != ob.transform || t.name == "Cost") continue;
                Undo.RecordObject(t, "Open label");
                t.text = "OPEN"; t.color = new Color(0.16f, 0.11f, 0.02f);
                t.enableAutoSizing = false; t.fontSize = 48; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
                var trt = (RectTransform)t.transform; Undo.RecordObject(trt, "Open label area");
                trt.anchorMin = new Vector2(0, 0.45f); trt.anchorMax = new Vector2(1, 1); trt.offsetMin = Vector2.zero; trt.offsetMax = new Vector2(0, -1 * PX);
            }
            GameObject ci = Child(ob.transform, "CostCoin", true);
            var cii = ci.GetComponent<Image>(); cii.sprite = coin; cii.preserveAspect = true; cii.raycastTarget = false;
            Pin(ci, -5, -3.5f, 7, 7);
            GameObject ct = Child(ob.transform, "Cost", false);
            var ctt = ct.GetComponent<TextMeshProUGUI>(); if (ctt == null) ctt = ct.AddComponent<TextMeshProUGUI>();
            ctt.text = LootBoxManager.Cost.ToString(); ctt.color = new Color(0.16f, 0.11f, 0.02f);
            ctt.enableAutoSizing = false; ctt.fontSize = 34; ctt.fontStyle = FontStyles.Bold;
            ctt.alignment = TextAlignmentOptions.MidlineLeft; ctt.raycastTarget = false;
            Pin(ct, 9, -3.5f, 22, 7);
        }

        // balance pill top-right
        if (ui.balanceLabel != null)
        {
            Transform bt = ui.balanceLabel.transform;
            GameObject pill = Child(panel, "BalancePill", true);
            pill.transform.SetSiblingIndex(bt.GetSiblingIndex());
            var pi = pill.GetComponent<Image>();
            pi.sprite = tile; pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = MULT; pi.color = new Color(0.13f, 0.14f, 0.19f); pi.raycastTarget = false;
            TopRight(pill, 10, 6, 46, 11);
            GameObject pc = Child(pill.transform, "CoinIcon", true);
            var pci = pc.GetComponent<Image>(); pci.sprite = coin; pci.preserveAspect = true; pci.raycastTarget = false;
            var pcrt = (RectTransform)pc.transform; pcrt.anchorMin = pcrt.anchorMax = new Vector2(0, 0.5f); pcrt.pivot = new Vector2(0, 0.5f);
            pcrt.sizeDelta = new Vector2(7 * PX, 7 * PX); pcrt.anchoredPosition = new Vector2(3 * PX, 1 * PX);
            TopRight(bt.gameObject, 10, 6, 46, 11);
            Undo.RecordObject(ui.balanceLabel, "Balance");
            ui.balanceLabel.alignment = TextAlignmentOptions.MidlineRight; ui.balanceLabel.color = new Color(0.95f, 0.76f, 0.2f);
            ui.balanceLabel.enableAutoSizing = false; ui.balanceLabel.fontSize = 36; ui.balanceLabel.fontStyle = FontStyles.Bold;
            ui.balanceLabel.margin = new Vector4(10 * PX, 0, 3 * PX, 2 * PX);
            ui.balanceLabel.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // CLOSE above the rim
        Transform close = panel.Find("CloseBtn");
        if (close != null)
        {
            var rt = (RectTransform)close; Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(400, 152); rt.anchoredPosition = new Vector2(0, 4 * PX);
            close.SetAsLastSibling();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Loot Box done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── helpers ─────────────────────────────────────────────────
    static void Txt(TMP_Text t, float size)
    {
        Undo.RecordObject(t, "Text");
        t.enableAutoSizing = false; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white;
        t.textWrappingMode = TextWrappingModes.Normal;
    }
    static GameObject Child(Transform parent, string name, bool withImage)
    {
        Transform t = parent.Find(name);
        if (t != null) return t.gameObject;
        GameObject g = withImage ? new GameObject(name, typeof(RectTransform), typeof(Image)) : new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(g, "Create " + name);
        g.transform.SetParent(parent, false);
        return g;
    }
    // offsets from the middle of the screen in art px (y up = positive)
    static void Mid(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, y * PX);
    }
    // inside a button: offsets from its center
    static void Pin(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(x * PX, y * PX);
    }
    static void TopRight(GameObject g, float right, float top, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(-right * PX, -top * PX);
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
