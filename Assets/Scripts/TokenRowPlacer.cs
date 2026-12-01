using UnityEngine;

/// <summary>
/// Keeps the main menu token row (skate coin, count, +) in the top-right corner.
/// If the screen is too narrow and the row would cover the E card of the menu art,
/// it drops to just below the E card instead. Checks again whenever the screen size changes.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class TokenRowPlacer : MonoBehaviour
{
    public RectTransform decor;                     // MainMenuPanel/Safe/Decor (preserve aspect image)
    public float artWidth = 240f, artHeight = 135f; // size of the decor art in pixels
    public float eRightPx = 208f;                   // right edge of the E card, in art pixels
    public float eBottomPx = 56f;                   // bottom of the E card, in art pixels
    public Vector2 corner = new Vector2(-40f, -24f);
    public float gap = 16f;

    RectTransform rt, parent;
    Vector2 lastParent, lastDecor;
    float lastWidth = -1f;

    void Awake()
    {
        rt = (RectTransform)transform;
        parent = (RectTransform)transform.parent;
    }

    void OnEnable() { lastWidth = -1f; }

    void LateUpdate()
    {
        if (decor == null || parent == null) return;
        if (parent.rect.size == lastParent && decor.rect.size == lastDecor && Mathf.Approximately(rt.rect.width, lastWidth)) return;
        lastParent = parent.rect.size; lastDecor = decor.rect.size; lastWidth = rt.rect.width;
        Place();
    }

    void Place()
    {
        Rect d = decor.rect;
        float s = Mathf.Min(d.width / artWidth, d.height / artHeight);   // how big one art pixel is
        // bottom-right corner of the E card, in the decor's own space
        Vector3 eLocal = new Vector3(d.center.x - artWidth * s / 2f + eRightPx * s,
                                     d.center.y + artHeight * s / 2f - eBottomPx * s, 0f);
        Vector3 e = parent.InverseTransformPoint(decor.TransformPoint(eLocal));

        float rowLeft = parent.rect.xMax + corner.x - rt.rect.width;
        if (rowLeft >= e.x + gap)
            rt.anchoredPosition = corner;                                              // fits: top right
        else
            rt.anchoredPosition = new Vector2(corner.x, e.y - parent.rect.yMax - gap); // narrow: under the E
    }
}
