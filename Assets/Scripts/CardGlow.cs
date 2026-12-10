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
    static Sprite glowSprite;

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
    }

    // The glow is switched with enabled (HandUIManager.SetGlow); the halo follows it.
    void OnEnable()  { if (halo != null) halo.gameObject.SetActive(true); }
    void OnDisable() { if (halo != null) halo.gameObject.SetActive(false); }

    void Update()
    {
        if (halo == null) return;
        // Breathe the alpha between ~0.30 and ~0.80
        float a = 0.30f + 0.50f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f));
        halo.color = new Color(glowColor.r, glowColor.g, glowColor.b, a);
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
