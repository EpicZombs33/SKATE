using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lays the hand out like real held cards: a gentle fan, slightly overlapping, centered.
/// The card under your finger / mouse pops up and is drawn on top of its neighbours
/// (by moving it to the end of the hand's draw order — no extra canvases, so it can never
/// show on top of the pause menu or other pop-ups).
/// Cards being dragged leave the hand (CardDragHandler); they keep their slot and come back to it.
/// </summary>
public class HandFanLayout : MonoBehaviour
{
    public float step = 115f;          // distance between card centers
    public float anglePerCard = 3f;    // tilt per card away from the middle
    public float arcDrop = 4f;         // how much the outer cards dip (grows with distance squared)
    public float liftOnTouch = 24f;    // how far the touched card pops up
    public float speed = 16f;          // how fast cards ease into place

    readonly List<RectTransform> order = new List<RectTransform>();   // the hand's real left-to-right order

    /// <summary>HandUIManager calls this after the hand changes so the fan matches the hand's order.</summary>
    public void SetOrder(List<RectTransform> cards)
    {
        order.Clear();
        foreach (var c in cards) if (c != null) order.Add(c);
    }

    void LateUpdate()
    {
        // keep a stable order: drop destroyed cards, add new ones at the end
        order.RemoveAll(r => r == null);
        foreach (Transform c in transform)
            if (c is RectTransform rc && !order.Contains(rc)) order.Add(rc);

        var here = new List<RectTransform>();
        foreach (var r in order) if (r.parent == transform) here.Add(r);   // skip a card that's being dragged

        int n = here.Count;
        float mid = (n - 1) / 2f;
        RectTransform touched = null;
        for (int i = 0; i < n; i++)
        {
            var rt = here[i];
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            float j = i - mid;
            var hover = rt.GetComponent<CardHoverEffect>();
            bool up = hover != null && hover.IsHovering;
            if (up) touched = rt;

            Vector2 target = new Vector2(j * step, -j * j * arcDrop + (up ? liftOnTouch : 0f));
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, target, Time.unscaledDeltaTime * speed);
            float ang = up ? 0f : -j * anglePerCard;
            rt.localRotation = Quaternion.Lerp(rt.localRotation, Quaternion.Euler(0, 0, ang), Time.unscaledDeltaTime * speed);

            // clean up the old pop-to-front canvases from the first version of this script
            var cv = rt.GetComponent<Canvas>();
            if (cv != null && cv.overrideSorting) cv.overrideSorting = false;
        }

        // draw order: left to right, touched card last (on top)
        int idx = 0;
        foreach (var rt in here)
        {
            if (rt == touched) continue;
            if (rt.GetSiblingIndex() != idx) rt.SetSiblingIndex(idx);
            idx++;
        }
        if (touched != null && touched.GetSiblingIndex() != transform.childCount - 1) touched.SetAsLastSibling();
    }
}
