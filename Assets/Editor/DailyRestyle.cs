#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tools > Restyle Daily
/// Login streak strip with 7 day boxes, three mission cards with progress bars,
/// and CLOSE at the bottom above the rim. DailyUI.cs colors the boxes / fills the bars.
/// Everything is recorded with Undo (Ctrl+Z).
/// </summary>
public static class DailyRestyle
{
    const float PX = 8f, MULT = 1f / 8f;
    const string UI = "Assets/Sprites/UI/";
    static readonly Color Gold = new Color(0.95f, 0.76f, 0.2f);
    static readonly Color Sky  = new Color(0.50f, 0.75f, 0.94f);

    [MenuItem("Tools/Restyle Daily")]
    static void Restyle()
    {
        Sprite tile = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_tile_white.png");
        Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>(UI + "ui_card_bg.png");
        if (tile == null || card == null) { Debug.LogWarning("Restyle Daily: missing UI sprites"); return; }
        DailyUI ui = Object.FindObjectOfType<DailyUI>(true);
        if (ui == null || ui.panel == null) { Debug.LogWarning("Restyle Daily: no DailyUI found"); return; }
        Transform panel = ui.panel.transform;

        Undo.SetCurrentGroupName("Restyle Daily");
        int group = Undo.GetCurrentGroup();
        Undo.RecordObject(ui, "Daily style");

        // title
        Transform title = panel.Find("Title");
        if (title != null)
        {
            Anchor(title, new Vector2(0.15f, 0.885f), new Vector2(0.85f, 0.985f));
            var t = title.GetComponent<TMP_Text>();
            if (t != null) { Undo.RecordObject(t, "Title"); t.color = Color.white; t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 72; }
        }

        // ── streak strip ────────────────────────────────────────
        GameObject strip = Child(panel, "StreakStrip", true);
        Skin(strip.GetComponent<Image>(), card, Color.white);
        strip.GetComponent<Image>().raycastTarget = false;
        TopLeft(strip, 22, 19, 196, 24);
        strip.transform.SetSiblingIndex(title != null ? title.GetSiblingIndex() + 1 : 0);

        if (ui.streakLabel != null)
        {
            TopLeft(ui.streakLabel.gameObject, 26, 20, 90, 7);
            Txt(ui.streakLabel, TextAlignmentOptions.MidlineLeft, Gold, 12, 26);
            ui.streakLabel.transform.SetAsLastSibling();
        }

        ui.streakDays = new Image[7];
        for (int d = 0; d < 7; d++)
        {
            GameObject box = Child(panel, "Day" + d, true);
            Skin(box.GetComponent<Image>(), tile, new Color(0.17f, 0.19f, 0.25f));
            box.GetComponent<Image>().raycastTarget = false;
            TopLeft(box, 26 + d * 17, 28, 14, 12);
            GameObject lbl = Child(box.transform, "Label", false);
            var tmp = lbl.GetComponent<TextMeshProUGUI>(); if (tmp == null) tmp = lbl.AddComponent<TextMeshProUGUI>();
            tmp.text = "D" + (d + 1); tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 10; tmp.fontSizeMax = 18; tmp.raycastTarget = false;
            tmp.margin = new Vector4(0, 0, 0, 2 * PX);
            Fill(lbl);
            box.transform.SetAsLastSibling();
            ui.streakDays[d] = box.GetComponent<Image>();
        }

        if (ui.claimLoginButton != null)
        {
            GameObject cb = ui.claimLoginButton.gameObject;
            Skin(cb.GetComponent<Image>(), tile, new Color(0.18f, 0.62f, 0.28f));
            TopLeft(cb, 166, 21, 46, 13);
            foreach (var t in cb.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Claim label"); t.text = "CLAIM";
                t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 34; t.margin = new Vector4(0, 0, 0, 2 * PX);
            }
            cb.transform.SetAsLastSibling();
        }
        if (ui.loginRewardLabel != null)
        {
            TopLeft(ui.loginRewardLabel.gameObject, 166, 35, 46, 6);
            Txt(ui.loginRewardLabel, TextAlignmentOptions.Center, Gold, 10, 22);
            ui.loginRewardLabel.transform.SetAsLastSibling();
        }

        // ── missions header ─────────────────────────────────────
        Transform mh = panel.Find("MissionHeader");
        if (mh != null)
        {
            TopLeft(mh.gameObject, 60, 44, 120, 7);
            var t = mh.GetComponent<TMP_Text>(); if (t != null) Txt(t, TextAlignmentOptions.Center, Sky, 12, 28);
        }

        // ── mission cards ───────────────────────────────────────
        ui.missionBars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Transform row = panel.Find("MissionRow" + i);
            if (row == null) continue;
            Skin(row.GetComponent<Image>(), card, Color.white);
            TopLeft(row.gameObject, 22 + i * 67, 52, 62, 44);

            Transform t = row.Find("Title");     if (t != null) { Top(t.gameObject, 2, 58, 7);  Txt(t.GetComponent<TMP_Text>(), TextAlignmentOptions.Center, Color.white, 12, 30); }
            Transform d = row.Find("Desc");      if (d != null) { Top(d.gameObject, 9, 58, 6);  Txt(d.GetComponent<TMP_Text>(), TextAlignmentOptions.Center, new Color(0.75f, 0.77f, 0.83f), 10, 22); }

            GameObject bar = Child(row, "Bar", true);
            Skin(bar.GetComponent<Image>(), tile, new Color(0.08f, 0.09f, 0.12f)); bar.GetComponent<Image>().raycastTarget = false;
            Top(bar, 15, 46, 6);
            GameObject fill = Child(bar.transform, "Fill", true);
            var fi = fill.GetComponent<Image>();
            fi.sprite = tile; fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = 0;
            fi.color = Gold; fi.raycastTarget = false; fi.fillAmount = 0;
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1 * PX, 2 * PX); frt.offsetMax = new Vector2(-1 * PX, -1 * PX);
            ui.missionBars[i] = fi;

            Transform p = row.Find("Progress");  if (p != null) { Top(p.gameObject, 22, 58, 7); Txt(p.GetComponent<TMP_Text>(), TextAlignmentOptions.Center, Gold, 10, 24); }

            Transform cbt = row.Find("ClaimBtn");
            if (cbt != null)
            {
                Skin(cbt.GetComponent<Image>(), tile, new Color(0.29f, 0.31f, 0.38f));
                var rt = (RectTransform)cbt; Undo.RecordObject(rt, "Claim");
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
                rt.sizeDelta = new Vector2(46 * PX, 11 * PX); rt.anchoredPosition = new Vector2(0, 3 * PX);
                foreach (var tx in cbt.GetComponentsInChildren<TMP_Text>(true))
                { Undo.RecordObject(tx, "Claim text"); tx.enableAutoSizing = true; tx.fontSizeMin = 10; tx.fontSizeMax = 24; tx.margin = new Vector4(0, 0, 0, 2 * PX); }
            }
        }

        // ── CLOSE: bottom center, above the rim ─────────────────
        Transform close = panel.Find("CloseBtn");
        if (close != null)
        {
            var rt = (RectTransform)close; Undo.RecordObject(rt, "Close");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(400, 152);
            rt.anchoredPosition = new Vector2(0, 4 * PX);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Restyle Daily done. Press Ctrl+S to save, or Ctrl+Z to undo.");
    }

    // ── helpers (positions in art pixels from the panel's top-left) ──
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
    static void TopLeft(GameObject g, float x, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0, 1);   // measured from the top-center
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2((x - 120) * PX, -y * PX);
    }
    static void Top(GameObject g, float y, float w, float h)
    {
        var rt = (RectTransform)g.transform; Undo.RecordObject(rt, "Place");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(w * PX, h * PX); rt.anchoredPosition = new Vector2(0, -y * PX);
    }
    static void Fill(GameObject g)
    {
        var rt = (RectTransform)g.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
    static void Anchor(Transform t, Vector2 min, Vector2 max)
    {
        var rt = (RectTransform)t; Undo.RecordObject(rt, "Anchor");
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
    static void Txt(TMP_Text t, TextAlignmentOptions a, Color c, float min, float max)
    {
        if (t == null) return;
        Undo.RecordObject(t, "Text");
        t.alignment = a; t.color = c; t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max;
    }
}
#endif
