using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A soft, pulsing halo that spills out around a hand card to show it can be played
/// right now. Added at runtime by HandUIManager (only on the human's turn, only on
/// usable cards). Sits behind the card content so it reads as a glow ring.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class CardGlow : MonoBehaviour
{
    public Color glowColor = new Color(0.50f, 1f, 0.40f);   // lime "go" green

    Image halo;
    Image edge;                  // crisp bright border ON TOP of the card (the full-art cards hide most of the halo)
    static Sprite glowSprite, edgeSprite;

    void Start()
    {
        GameObject g = new GameObject("GlowHalo", typeof(RectTransform));
        g.transform.SetParent(transform, false);
        g.transform.SetSiblingIndex(0);                      // behind the card's content

        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-26f, -26f);              // spill the glow out past the edges
        rt.offsetMax = new Vector2(26f, 26f);

        halo = g.AddComponent<Image>();
        halo.sprite        = GetGlowSprite();
        halo.type          = Image.Type.Sliced;             // 9-slice keeps the soft edge crisp at any size
        halo.raycastTarget = false;
        halo.color         = glowColor;

        GameObject e = new GameObject("GlowEdge", typeof(RectTransform));
        e.transform.SetParent(transform, false);
        RectTransform ert = e.GetComponent<RectTransform>();
        ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one;
        ert.offsetMin = new Vector2(-5f, -5f); ert.offsetMax = new Vector2(5f, 5f);
        edge = e.AddComponent<Image>();
        edge.sprite = GetEdgeSprite();
        edge.type = Image.Type.Sliced;
        edge.fillCenter = false;
        edge.raycastTarget = false;
        edge.color = glowColor;
        e.SetActive(enabled);
    }

    // The glow is switched with enabled (HandUIManager.SetGlow); the halo follows it.
    void OnEnable()  { if (halo != null) halo.gameObject.SetActive(true);  if (edge != null) edge.gameObject.SetActive(true); }
    void OnDisable() { if (halo != null) halo.gameObject.SetActive(false); if (edge != null) edge.gameObject.SetActive(false); }

    void Update()
    {
        if (halo == null) return;
        // Breathe: halo ~0.55..1, bright edge ~0.75..1 (was a faint 0.30..0.80 halo only — hard to see)
        float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
        float a = 0.55f + 0.45f * k, ea = 0.75f + 0.25f * k;
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) { a = 0f; ea = 0f; }   // wait for the animation
        halo.color = new Color(glowColor.r, glowColor.g, glowColor.b, a);
        if (edge != null)
        {
            edge.color = new Color(glowColor.r, glowColor.g, glowColor.b, ea);
            if (edge.transform.GetSiblingIndex() != edge.transform.parent.childCount - 1) edge.transform.SetAsLastSibling();   // stay on top of the card art
        }
    }

    // A white frame 6 px thick (9-sliced, center not drawn) for the bright edge.
    static Sprite GetEdgeSprite()
    {
        if (edgeSprite != null) return edgeSprite;
        const int size = 32, t = 6;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool border = x < t || y < t || x >= size - t || y >= size - t;
                tex.SetPixel(x, y, border ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        tex.Apply();
        edgeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                   SpriteMeshType.FullRect, new Vector4(t, t, t, t));
        return edgeSprite;
    }

    // Builds (once) a white rounded rect that fades to transparent at the edges. The
    // Image tints it; 9-slice borders keep the soft falloff when stretched to a card.
    static Sprite GetGlowSprite()
    {
        if (glowSprite != null) return glowSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

        float falloff = size * 0.45f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distFromEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float a = Mathf.Clamp01(distFromEdge / falloff);
                a *= a;   // ease — solid core, soft rim
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();

        glowSprite = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(26, 26, 26, 26));
        return glowSprite;
    }
}
