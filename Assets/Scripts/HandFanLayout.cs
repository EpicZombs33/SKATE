using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lays the hand out like real held cards: a gentle fan, slightly overlapping, centered.
/// The card under your finger / mouse pops up and comes to the front so you can read it.
/// Cards being dragged leave the hand (CardDragHandler), so they're never fought over.
/// Put on HandPanel instead of a HorizontalLayoutGroup (Tools > Game Screen - 6 Bottom Area does it).
/// </summary>
public class HandFanLayout : MonoBehaviour
{
    public float step = 115f;          // distance between card centers
    public float anglePerCard = 3f;    // tilt per card away from the middle
    public float arcDrop = 4f;         // how much the outer cards dip (grows with distance squared)
    public float liftOnTouch = 24f;    // how far the touched card pops up
    public float speed = 16f;          // how fast cards ease into place

    void LateUpdate()
    {
        int n = transform.childCount;
        float mid = (n - 1) / 2f;
        for (int i = 0; i < n; i++)
        {
            var rt = transform.GetChild(i) as RectTransform;
            if (rt == null) continue;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

            float j = i - mid;
            var hover = rt.GetComponent<CardHoverEffect>();
            bool up = hover != null && hover.IsHovering;

            Vector2 target = new Vector2(j * step, -j * j * arcDrop + (up ? liftOnTouch : 0f));
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, target, Time.deltaTime * speed);
            float ang = up ? 0f : -j * anglePerCard;
            rt.localRotation = Quaternion.Lerp(rt.localRotation, Quaternion.Euler(0, 0, ang), Time.deltaTime * speed);

            Front(rt.gameObject, up);
        }
    }

    // Bring a card in front of its neighbours (its own sorting layer) while touched.
    static void Front(GameObject card, bool on)
    {
        var c = card.GetComponent<Canvas>();
        if (!on) { if (c != null && c.overrideSorting) c.overrideSorting = false; return; }
        if (c == null)
        {
            c = card.AddComponent<Canvas>();
            if (card.GetComponent<GraphicRaycaster>() == null) card.AddComponent<GraphicRaycaster>();
        }
        c.overrideSorting = true;
        c.sortingOrder = 50;
    }
}
