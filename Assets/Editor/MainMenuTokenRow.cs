#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Main Menu - Token Row
/// Puts the skate coin, the token number and the + button in one row in the top-right corner.
/// TokenRowPlacer drops the row under the E card on narrow screens so it never covers it.
/// Recorded with Undo (Ctrl+Z).
/// </summary>
public static class MainMenuTokenRow
{
    const string CoinPath = "Assets/Sprites/UI/icon_skatecoin.png";

    [MenuItem("Tools/Main Menu - Token Row")]
    static void Apply()
    {
        var imp = AssetImporter.GetAtPath(CoinPath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Token Row: missing " + CoinPath); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoinPath);

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        Transform menuSafe = canvas != null ? canvas.transform.Find("MenuSafe") : null;
        Transform decor = canvas != null ? canvas.transform.Find("MainMenuPanel/Safe/Decor") : null;
        GameObject label = Find("MenuCoinLabel");
        GameObject plus = Find("GetTokensButton");
        if (menuSafe == null || label == null || plus == null || coinSprite == null)
        { Debug.LogWarning("Token Row: couldn't find MenuSafe, MenuCoinLabel, GetTokensButton or the coin sprite"); return; }

        Undo.SetCurrentGroupName("Main Menu - Token Row");
        int group = Undo.GetCurrentGroup();

        // the row container
        Transform rowT = menuSafe.Find("TokenRow");
        if (rowT == null)
        {
            var g = new GameObject("TokenRow", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "TokenRow");
            g.transform.SetParent(menuSafe, false);
            rowT = g.transform;
        }
        var row = (RectTransform)rowT;
        Undo.RecordObject(row, "TokenRow");
        row.anchorMin = Vector2.one; row.anchorMax = Vector2.one; row.pivot = Vector2.one;
        row.sizeDelta = new Vector2(300, 72);
        row.anchoredPosition = new Vector2(-40, -24);

        var hlg = Get<HorizontalLayoutGroup>(rowT.gameObject);
        Undo.RecordObject(hlg, "Row layout");
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.spacing = 12;
        hlg.childControlWidth = true; hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
        var fit = Get<ContentSizeFitter>(rowT.gameObject);
        Undo.RecordObject(fit, "Row fit");
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        // the coin
        Transform coinT = rowT.Find("TokenCoin");
        if (coinT == null)
        {
            var g = new GameObject("TokenCoin", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(g, "TokenCoin");
            g.transform.SetParent(rowT, false);
            coinT = g.transform;
        }
        var coinImg = coinT.GetComponent<Image>();
        Undo.RecordObject(coinImg, "Coin");
        coinImg.sprite = coinSprite; coinImg.preserveAspect = true; coinImg.raycastTarget = false; coinImg.color = Color.white;
        ((RectTransform)coinT).sizeDelta = new Vector2(72, 72);
        Pref(coinT.gameObject, 72);

        // the number and the +
        Undo.SetTransformParent(label.transform, rowT, false, "Label into row");
        Undo.SetTransformParent(plus.transform, rowT, false, "Plus into row");
        Undo.SetSiblingIndex(coinT, 0, "Order coin");
        Undo.SetSiblingIndex(label.transform, 1, "Order label");
        Undo.SetSiblingIndex(plus.transform, 2, "Order plus");

        var lrt = (RectTransform)label.transform;
        Undo.RecordObject(lrt, "Label size");
        lrt.sizeDelta = new Vector2(lrt.sizeDelta.x, 56);
        var t = label.GetComponent<TMP_Text>();
        if (t != null)
        {
            Undo.RecordObject(t, "Label text");
            t.enableAutoSizing = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.alignment = TextAlignmentOptions.MidlineLeft;
        }
        var cd = label.GetComponent<CoinDisplay>();
        if (cd != null) { Undo.RecordObject(cd, "Number only"); cd.numberOnly = true; }

        var prt = (RectTransform)plus.transform;
        Undo.RecordObject(prt, "Plus size");
        prt.sizeDelta = new Vector2(64, 70);
        Pref(plus, 64);

        // keep it off the E card on narrow screens
        var placer = Get<TokenRowPlacer>(rowT.gameObject);
        Undo.RecordObject(placer, "Placer");
        placer.decor = decor as RectTransform;
        if (decor == null) Debug.LogWarning("Token Row: couldn't find MainMenuPanel/Safe/Decor — set TokenRowPlacer.Decor by hand");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Token Row done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    static T Get<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c == null) c = Undo.AddComponent<T>(go);
        return c;
    }

    static void Pref(GameObject go, float w)
    {
        var le = Get<LayoutElement>(go);
        Undo.RecordObject(le, "Pref width");
        le.preferredWidth = w; le.minWidth = w;
    }

    static GameObject Find(string name)
    {
        foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
            if (tr.name == name && !EditorUtility.IsPersistent(tr) && tr.gameObject.scene.IsValid()) return tr.gameObject;
        return null;
    }
}
#endif
