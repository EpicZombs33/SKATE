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

        openPanel = new GameObject("WildcardPicker", typeof(RectTransform));
        var rootRt = (RectTransform)openPanel.transform;
        rootRt.SetParent(parent, false);
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
        openPanel.transform.SetAsLastSibling();

        // Dim behind — tapping it backs out and returns the card to your hand.
        var dim = NewRect("Dim", rootRt);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0.02f, 0.78f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); onCancel?.Invoke(); });

        // Gold frame + dark inner, matching the Settings dialog.
        var panelRt = NewRect("Panel", rootRt);
        panelRt.anchorMin = panelRt.anchorMax = panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(1240f, 900f);
        panelRt.gameObject.AddComponent<Image>().color = new Color(0.90f, 0.40f, 0.95f);  // Wildcard magenta

        var inner = NewRect("Inner", panelRt);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(8f, 8f); inner.offsetMax = new Vector2(-8f, -8f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.086f, 0.094f, 0.14f);

        MakeText(inner, "Title", "CALL YOUR TRICK", 56, new Color(0.96f, 0.72f, 0.98f),
                 new Vector2(0f, 382f), new Vector2(1180f, 72f), font);
        MakeText(inner, "Sub", "Everyone has to match whatever you pick.", 30,
                 new Color(0.78f, 0.80f, 0.88f),
                 new Vector2(0f, 318f), new Vector2(1180f, 48f), font);

        string[] tricks = DeckManager.TrickNames;
        for (int i = 0; i < tricks.Length; i++)
        {
            string trick = tricks[i];                       // own copy per button
            float x = (i % 2 == 0) ? -300f : 300f;
            float y = 225f - (i / 2) * 108f;
            MakeButton(inner, "Pick_" + trick, trick, new Vector2(x, y), new Vector2(560f, 96f),
                       CardDisplay.TrickAccent(trick), 36f, font,
                       () => { Close(); onPick?.Invoke(trick); });
        }

        MakeButton(inner, "CancelBtn", "NEVER MIND", new Vector2(0f, -336f), new Vector2(420f, 96f),
                   new Color(0.23f, 0.24f, 0.31f), 34f, font,
                   () => { Close(); onCancel?.Invoke(); });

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
        TMP_Text any = parent.GetComponentInChildren<TMP_Text>(true);
        return any != null ? any.font : null;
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

    static void MakeButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size,
                           Color fill, float textSize, TMP_FontAsset font,
                           UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.gameObject.AddComponent<Image>().color = fill;
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        MakeText(rt, "Label", label, textSize, Color.white, Vector2.zero,
                 new Vector2(size.x - 20f, size.y - 16f), font);
    }
}
