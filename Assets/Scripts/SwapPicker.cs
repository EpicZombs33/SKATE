using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// "WHO DO YOU SWAP WITH?" — shown when you play the Swap card against 2+ opponents.
/// One button per skater still in the game (avatar, name, how many cards they hold).
/// Same look as the Wildcard picker; built in code, nothing to wire up.
/// </summary>
public class SwapPicker : MonoBehaviour
{
    static GameObject openPanel;
    public static bool IsOpen => openPanel != null;

    public static bool Show(Transform anchor, List<Player> choices, System.Action<Player> onPick, System.Action onCancel,
                            string title = "WHO DO YOU SWAP WITH?", string sub = "You trade your whole hand with theirs.")
    {
        Close();
        Canvas canvas = anchor != null ? anchor.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || choices == null || choices.Count == 0) return false;

        RectTransform parent = canvas.rootCanvas.GetComponent<RectTransform>();
        TMP_Text any = parent.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = any != null ? any.font : null;

        openPanel = new GameObject("SwapPicker", typeof(RectTransform));
        var root = (RectTransform)openPanel.transform;
        root.SetParent(parent, false);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        openPanel.transform.SetAsLastSibling();

        var dim = NewRect("Dim", root);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0.02f, 0.78f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); onCancel?.Invoke(); });

        float w = Mathf.Max(760f, choices.Count * 330f + 120f);
        var panel = NewRect("Panel", root);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(w, 640f);
        panel.gameObject.AddComponent<Image>().color = new Color(0.95f, 0.63f, 0.12f);   // Swap gold

        var inner = NewRect("Inner", panel);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(8f, 8f); inner.offsetMax = new Vector2(-8f, -8f);
        inner.gameObject.AddComponent<Image>().color = new Color(0.086f, 0.094f, 0.14f);

        MakeText(inner, "Title", title, 54, new Color(1f, 0.8f, 0.3f), new Vector2(0, 248), new Vector2(w - 60, 70), font);
        MakeText(inner, "Sub", sub, 30, new Color(0.78f, 0.80f, 0.88f), new Vector2(0, 188), new Vector2(w - 60, 44), font);

        for (int i = 0; i < choices.Count; i++)
        {
            Player p = choices[i];
            float x = (i - (choices.Count - 1) * 0.5f) * 330f;
            var btn = NewRect("Pick_" + p.playerName, inner);
            btn.anchorMin = btn.anchorMax = btn.pivot = new Vector2(0.5f, 0.5f);
            btn.anchoredPosition = new Vector2(x, -10); btn.sizeDelta = new Vector2(300, 300);
            btn.gameObject.AddComponent<Image>().color = new Color(0.17f, 0.19f, 0.25f);
            btn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); onPick?.Invoke(p); });

            Sprite face = null;
            if (p.avatarIndex >= 0 && p.avatarIndex < AINames.Avatars.Length)
                face = Resources.Load<Sprite>("Tour/avatar_" + AINames.Avatars[p.avatarIndex]);
            if (face != null)
            {
                var img = NewRect("Face", btn);
                img.anchorMin = img.anchorMax = img.pivot = new Vector2(0.5f, 0.5f);
                img.anchoredPosition = new Vector2(0, 40); img.sizeDelta = new Vector2(150, 150);
                var im = img.gameObject.AddComponent<Image>(); im.sprite = face; im.raycastTarget = false;
            }
            MakeText(btn, "Name", p.playerName, 32, Color.white, new Vector2(0, -68), new Vector2(280, 44), font);
            MakeText(btn, "Cards", p.hand.hand.Count + " cards", 26, new Color(0.78f, 0.80f, 0.88f), new Vector2(0, -110), new Vector2(280, 36), font);
        }

        var cancel = NewRect("CancelBtn", inner);
        cancel.anchorMin = cancel.anchorMax = cancel.pivot = new Vector2(0.5f, 0.5f);
        cancel.anchoredPosition = new Vector2(0, -238); cancel.sizeDelta = new Vector2(420, 90);
        cancel.gameObject.AddComponent<Image>().color = new Color(0.23f, 0.24f, 0.31f);
        cancel.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); onCancel?.Invoke(); });
        MakeText(cancel, "Label", "NEVER MIND", 34, Color.white, Vector2.zero, new Vector2(400, 74), font);
        return true;
    }

    public static void Close()
    {
        if (openPanel != null) Destroy(openPanel);
        openPanel = null;
    }

    static RectTransform NewRect(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void MakeText(RectTransform parent, string name, string body, float size, Color col,
                         Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = body; t.fontSize = size; t.color = col;
        t.enableAutoSizing = true; t.fontSizeMin = size * 0.5f; t.fontSizeMax = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        if (font != null) t.font = font;
    }
}
