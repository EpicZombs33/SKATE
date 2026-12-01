#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Token Store
/// Turns the pack list into a centered row of pixel cards (icon, amount, ribbon, price),
/// adds the balance pill, hides the subtitle, and lifts CLOSE off the rim.
/// Purchases and ads are untouched. Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class TokenStoreRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/";

    [MenuItem("Tools/Restyle Token Store")]
    static void Restyle()
    {
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        Sprite coin = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "icon_coin.png");
        Sprite tv   = Import(UI + "icon_watch_ad.png");
        Sprite[] piles = { Import(UI + "icon_coins_1.png"), Import(UI + "icon_coins_2.png"),
                           Import(UI + "icon_coins_3.png"), Import(UI + "icon_coins_4.png") };
        if (tile == null || card == null || coin == null || tv == null) { Debug.LogWarning("Restyle Token Store: missing sprites in " + UI); return; }

        TokenStoreUI ui = Object.FindObjectOfType<TokenStoreUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Restyle Token Store: no TokenStoreUI found"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Token Store");
        int group = Undo.GetCurrentGroup();

        Undo.RecordObject(ui, "Token style");
        ui.adIcon = tv;
        ui.packIcons = piles;
        ui.ribbonColors = new[] {
            new Color(0.95f, 0.45f, 0.10f),   // pack_s (no tag, ribbon hidden)
            new Color(0.18f, 0.55f, 0.88f),   // POPULAR - blue
            new Color(0.69f, 0.23f, 0.82f),   // BEST VALUE - purple
            new Color(0.89f, 0.23f, 0.31f) }; // +40% BONUS - red

        // title, subtitle, balance pill
        Transform title = panel.Find("TokenTitle");
        if (title != null) Anchor(title, new Vector2(0.15f, 0.87f), new Vector2(0.85f, 0.97f));
        Transform sub = panel.Find("TokenSubtitle");
        if (sub != null) { Undo.RecordObject(sub.gameObject, "Hide subtitle"); sub.gameObject.SetActive(false); }

        if (ui.balanceText != null)
        {
            Transform bt = ui.balanceText.transform;
            GameObject pill = Child(panel, "BalancePill", true);
            pill.transform.SetSiblingIndex(bt.GetSiblingIndex());
            Skin(pill.GetComponent<Image>(), tile, new Color(0.13f, 0.14f, 0.19f));
            pill.GetComponent<Image>().raycastTarget = false;
            Place(pill, new Vector2(0.5f, 1), new Vector2(0, -21 * PX), new Vector2(84 * PX, 11 * PX));
            GameObject ci = Child(pill.transform, "CoinIcon", true);
            var cim = ci.GetComponent<Image>(); cim.sprite = coin; cim.preserveAspect = true; cim.raycastTarget = false;
            var crt = (RectTransform)ci.transform; crt.anchorMin = crt.anchorMax = new Vector2(0, 0.5f); crt.pivot = new Vector2(0, 0.5f);
            crt.sizeDelta = new Vector2(7 * PX, 7 * PX); crt.anchoredPosition = new Vector2(3 * PX, 1 * PX);

            Place(bt.gameObject, new Vector2(0.5f, 1), new Vector2(0, -21 * PX), new Vector2(84 * PX, 11 * PX));
            Undo.RecordObject(ui.balanceText, "Balance");
            ui.balanceText.alignment = TextAlignmentOptions.Center;
            ui.balanceText.margin = new Vector4(8 * PX, 0, 2 * PX, 2 * PX);
            ui.balanceText.enableAutoSizing = true; ui.balanceText.fontSizeMin = 14; ui.balanceText.fontSizeMax = 28;
            ui.balanceText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // content: centered horizontal row of cards
        if (ui.contentParent != null)
        {
            GameObject content = ui.contentParent.gameObject;
            var vlg = content.GetComponent<VerticalLayoutGroup>(); if (vlg != null) Undo.DestroyObjectImmediate(vlg);
            var hlg = content.GetComponent<HorizontalLayoutGroup>(); if (hlg == null) hlg = Undo.AddComponent<HorizontalLayoutGroup>(content);
            hlg.spacing = 3 * PX; hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            var fit = content.GetComponent<ContentSizeFitter>(); if (fit == null) fit = Undo.AddComponent<ContentSizeFitter>(content);
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rt = (RectTransform)content.transform; Undo.RecordObject(rt, "Content");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -6 * PX);
        }

        // card template
        if (ui.entryPrefab != null)
        {
            GameObject row = ui.entryPrefab;
            foreach (var lg in row.GetComponents<HorizontalOrVerticalLayoutGroup>()) Undo.DestroyObjectImmediate(lg);
            Skin(row.GetComponent<Image>(), card, Color.white);
            var le = row.GetComponent<LayoutElement>(); if (le == null) le = Undo.AddComponent<LayoutElement>(row);
            Undo.RecordObject(le, "Card size");
            le.minWidth = le.preferredWidth = 40 * PX; le.minHeight = le.preferredHeight = 66 * PX;

            GameObject icon = Child(row.transform, "Icon", true);
            var ii = icon.GetComponent<Image>(); ii.preserveAspect = true; ii.raycastTarget = false;
            Place(icon, new Vector2(0.5f, 1), new Vector2(0, -4 * PX), new Vector2(30 * PX, 24 * PX));

            Transform amt = row.transform.Find("Amount");
            if (amt != null)
            {
                Place(amt.gameObject, new Vector2(0.5f, 1), new Vector2(0, -28 * PX), new Vector2(38 * PX, 14 * PX));
                var t = amt.GetComponent<TMP_Text>();
                if (t != null)
                {
                    Undo.RecordObject(t, "Amount");
                    t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.95f, 0.76f, 0.2f);
                    t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 44; t.lineSpacing = -20;
                }
            }

            GameObject rib = Child(row.transform, "Ribbon", true);
            Skin(rib.GetComponent<Image>(), tile, new Color(0.18f, 0.55f, 0.88f));
            rib.GetComponent<Image>().raycastTarget = false;
            var rrt = (RectTransform)rib.transform; Undo.RecordObject(rrt, "Ribbon");
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1); rrt.pivot = new Vector2(0.5f, 0);
            rrt.sizeDelta = new Vector2(36 * PX, 9 * PX); rrt.anchoredPosition = new Vector2(0, -5 * PX);
            Transform bonus = row.transform.Find("Bonus");
            if (bonus != null)
            {
                Undo.SetTransformParent(bonus, rib.transform, "Bonus into ribbon");
                var brt = (RectTransform)bonus; Undo.RecordObject(brt, "Bonus");
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.pivot = new Vector2(0.5f, 0.5f);
                brt.offsetMin = new Vector2(1 * PX, 2 * PX); brt.offsetMax = new Vector2(-1 * PX, 0);
                var bt = bonus.GetComponent<TMP_Text>();
                if (bt != null) { Undo.RecordObject(bt, "Bonus text"); bt.alignment = TextAlignmentOptions.Center; bt.color = Color.white; bt.enableAutoSizing = true; bt.fontSizeMin = 10; bt.fontSizeMax = 22; }
            }

            Transform buy = row.transform.Find("BuyButton");
            if (buy != null)
            {
                var bi = buy.GetComponent<Image>();
                Skin(bi, tile, new Color(0.18f, 0.62f, 0.28f));
                Place(buy.gameObject, new Vector2(0.5f, 0), new Vector2(0, 4 * PX), new Vector2(32 * PX, 11 * PX));
                foreach (var t in buy.GetComponentsInChildren<TMP_Text>(true))
                {
                    Undo.RecordObject(t, "Price");
                    t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 30; t.margin = new Vector4(0, 0, 0, 2 * PX);
                }
            }
            rib.transform.SetAsLastSibling();   // ribbon drawn on top of the card edge
        }

        // CLOSE above the rim
        Transform close = panel.Find("TokenCloseButton");
        if (close != null)
        {
            var rt = (RectTransform)close; Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Token Store done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    [MenuItem("Tools/Restyle Token Store - Balance Up")]
    static void BalanceUp()
    {
        TokenStoreUI ui = Object.FindObjectOfType<TokenStoreUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Balance Up: no TokenStoreUI found"); return; }
        Transform panel = ui.panel.transform;
        Undo.SetCurrentGroupName("Balance Up");
        int group = Undo.GetCurrentGroup();

        Transform title = panel.Find("TokenTitle");
        if (title != null) Anchor(title, new Vector2(0.15f, 0.885f), new Vector2(0.85f, 0.985f));
        Transform pill = panel.Find("BalancePill");
        if (pill != null) Place(pill.gameObject, new Vector2(0.5f, 1), new Vector2(0, -16 * PX), new Vector2(84 * PX, 11 * PX));
        if (ui.balanceText != null) Place(ui.balanceText.gameObject, new Vector2(0.5f, 1), new Vector2(0, -16 * PX), new Vector2(84 * PX, 11 * PX));

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Balance Up done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── helpers ─────────────────────────────────────────────────
    static GameObject Child(Transform parent, string name, bool withImage)
    {
        Transform t = parent.Find(name);
        if (t != null) return t.gameObject;
        GameObject g = withImage ? new GameObject(name, typeof(RectTransform), typeof(Image)) : new GameObject(name, typeof(RectTransform));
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
    static void Anchor(Transform t, Vector2 min, Vector2 max)
    {
        var rt = (RectTransform)t; Undo.RecordObject(rt, "Anchor");
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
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
