using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// The panel that asks "which trick is this Wildcard?" when you LEAD with a Wildcard.
///
/// A Wildcard used to be dead weight on offense: it matched any trick AND any trick
/// matched it, so leading one let the next player answer with literally anything in
/// their hand. Now the owner names the trick — same idea as a wild in Uno.
///
/// Answering someone else's trick with a Wildcard does NOT open this panel; there the
/// Wildcard is a free save and still matches anything.
///
/// Built entirely in code, so there's nothing to wire up in the Inspector.
/// </summary>
public class WildcardPicker : MonoBehaviour
{
    static GameObject openPanel;

    /// <summary>True while the panel is on screen (blocks other input paths).</summary>
    public static bool IsOpen => openPanel != null;

    /// <summary>
    /// Shows the picker. <paramref name="onPick"/> gets the chosen trick name,
    /// <paramref name="onCancel"/> runs if the player backs out.
    /// Returns false if there's no canvas to draw on — the caller should then fall
    /// back to playing the Wildcard the old way rather than eating the card.
    /// </summary>
    public static bool Show(Transform anchor, System.Action<string> onPick, System.Action onCancel)
    {
        Close();

        Canvas canvas = null;
        if (anchor != null) canvas = anchor.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("WildcardPicker: no Canvas found — playing the Wildcard without a choice.");
            return false;
        }

        RectTransform parent = canvas.rootCanvas.GetComponent<RectTransform>();
        TMP_FontAsset font = FindFont(parent);
        Sprite frame = Resources.Load<Sprite>("Tour/panel_frame_a");
        Sprite tile  = Resources.Load<Sprite>("Tour/ui_tile_white");
        // OllieRun art is imported as plain textures (not sprites), so make the star sprite here
        Sprite star = null;
        Texture2D st = Resources.Load<Texture2D>("OllieRun/star_small_full");
        if (st != null) { st.filterMode = FilterMode.Point; star = Sprite.Create(st, new Rect(0, 0, st.width, st.height), new Vector2(0.5f, 0.5f), 100f); }
        Player me = GameManager.Instance != null && GameManager.Instance.players.Count > 0 ? GameManager.Instance.players[0] : null;

        openPanel = new GameObject("WildcardPicker", typeof(RectTransform));
        var rootRt = (RectTransform)openPanel.transform;
        rootRt.SetParent(parent, false);
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
        openPanel.transform.SetAsLastSibling();

        // Dim behind -- tapping it backs out and returns the card to your hand.
        var dim = NewRect("Dim", rootRt);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0.02f, 0.80f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); onCancel?.Invoke(); });

        // chunky pixel frame in Wildcard purple, dark inside (same frame as the Tour / Shop screens)
        var panelRt = NewRect("Panel", rootRt);
        panelRt.anchorMin = panelRt.anchorMax = panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(1240f, 920f);
        Pixel(panelRt.gameObject.AddComponent<Image>(), frame, new Color(0.70f, 0.38f, 0.92f), 0.25f);

        var inner = NewRect("Inner", panelRt);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(20f, 20f); inner.offsetMax = new Vector2(-20f, -20f);
        Pixel(inner.gameObject.AddComponent<Image>(), tile, new Color(0.075f, 0.08f, 0.12f), 0.25f);

        var title = MakeText(inner, "Title", "CALL YOUR TRICK", 64, new Color(1f, 0.82f, 0.25f),
                 new Vector2(0f, 380f), new Vector2(1160f, 80f), font);
        title.outlineWidth = 0.22f; title.outlineColor = new Color32(0, 0, 0, 255);
        var sub = MakeText(inner, "Sub", "Everyone has to match whatever you pick.", 30,
                 new Color(0.80f, 0.82f, 0.90f), new Vector2(0f, 318f), new Vector2(1160f, 44f), font);
        sub.outlineWidth = 0.15f; sub.outlineColor = new Color32(0, 0, 0, 255);

        string[] tricks = DeckManager.TrickNames;
        for (int i = 0; i < tricks.Length; i++)
        {
            string trick = tricks[i];                       // own copy per button
            // 3 across (15 tricks since 1.0.0), 5 rows
            float x = (i % 3 - 1) * 386f;
            float y = 228f - (i / 3) * 112f;
            int stars = (int)LandingChance.TierOf(trick) + 1;
            int pct = me != null ? LandingChance.ChanceFor(me, trick) : -1;
            TrickButton(inner, trick, new Vector2(x, y), new Vector2(370f, 100f), CardDisplay.TrickAccent(trick),
                        stars, pct, font, tile, star, () => { Close(); onPick?.Invoke(trick); });
        }

        var cancel = MakeButton(inner, "CancelBtn", "NEVER MIND", new Vector2(0f, -352f), new Vector2(440f, 92f),
                   new Color(0.26f, 0.27f, 0.34f), 34f, font,
                   () => { Close(); onCancel?.Invoke(); });
        Pixel(cancel.GetComponent<Image>(), tile, new Color(0.26f, 0.27f, 0.34f), 0.25f);

        return true;
    }

    public static void Close()
    {
        if (openPanel != null) Destroy(openPanel);
        openPanel = null;
    }

    // ── tiny UI builders (same shapes SettingsUI uses) ───────────────────

    static TMP_FontAsset FindFont(RectTransform parent)
    {
        // the game's pixel font: the status line uses it ("YOUR TRICK WAS MATCHED...")
        if (UIManager.Instance != null && UIManager.Instance.statusText != null) return UIManager.Instance.statusText.font;
        foreach (TMP_Text t in parent.GetComponentsInChildren<TMP_Text>(true))
            if (t.font != null && !t.font.name.StartsWith("LiberationSans")) return t.font;
        TMP_Text any = parent.GetComponentInChildren<TMP_Text>(true);
        return any != null ? any.font : null;
    }

    static void Pixel(Image img, Sprite s, Color c, float ppuMul)
    {
        img.color = c;
        if (s == null) return;
        img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppuMul;
    }

    // a chunky trick button: colored pixel tile with a darker bottom lip, the trick name,
    // and its stars + your landing chance underneath
    static void TrickButton(RectTransform parent, string trick, Vector2 pos, Vector2 size, Color fill,
                            int stars, int pct, TMP_FontAsset font, Sprite tile, Sprite star,
                            UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect("Pick_" + trick, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var lip = rt.gameObject.AddComponent<Image>();
        Pixel(lip, tile, new Color(fill.r * 0.55f, fill.g * 0.55f, fill.b * 0.55f), 0.25f);   // darker edge = the 3D lip
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);

        var face = NewRect("Face", rt);
        face.anchorMin = Vector2.zero; face.anchorMax = Vector2.one;
        face.offsetMin = new Vector2(0f, 8f); face.offsetMax = Vector2.zero;
        var fi = face.gameObject.AddComponent<Image>(); fi.raycastTarget = false;
        Pixel(fi, tile, fill, 0.25f);

        var name = MakeText(face, "Label", trick.ToUpper(), 30f, Color.white, new Vector2(0f, 14f),
                            new Vector2(size.x - 24f, 44f), font);
        name.enableAutoSizing = true; name.fontSizeMin = 18f; name.fontSizeMax = 30f;
        name.outlineWidth = 0.22f; name.outlineColor = new Color32(0, 0, 0, 255);

        // stars on the left of the bottom line, landing % on the right
        const float st = 22f;
        float sx = -size.x * 0.5f + 22f;
        for (int k = 0; k < stars; k++)
        {
            var srt = NewRect("Star" + k, face);
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.pivot = new Vector2(0f, 0.5f);
            srt.anchoredPosition = new Vector2(sx + k * (st + 4f), -22f); srt.sizeDelta = new Vector2(st, st);
            var si = srt.gameObject.AddComponent<Image>(); si.raycastTarget = false;
            if (star != null) si.sprite = star; else si.color = new Color(1f, 0.85f, 0.2f);
        }
        if (pct >= 0)
        {
            var p = MakeText(face, "Pct", pct + "% to land", 22f, Color.white, new Vector2(size.x * 0.5f - 110f, -22f),
                             new Vector2(200f, 30f), font);
            p.alignment = TextAlignmentOptions.Right;
            p.outlineWidth = 0.2f; p.outlineColor = new Color32(0, 0, 0, 255);
        }
    }

    static RectTransform NewRect(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static TMP_Text MakeText(RectTransform parent, string name, string body, float size, Color col,
                             Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = body; t.fontSize = size; t.color = col;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        if (font != null) t.font = font;
        return t;
    }

    static RectTransform MakeButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size,
                           Color fill, float textSize, TMP_FontAsset font,
                           UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.gameObject.AddComponent<Image>().color = fill;
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        var t = MakeText(rt, "Label", label, textSize, Color.white, Vector2.zero,
                 new Vector2(size.x - 20f, size.y - 16f), font);
        t.outlineWidth = 0.2f; t.outlineColor = new Color32(0, 0, 0, 255);
        return rt;
    }
}
