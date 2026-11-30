using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Place this on your play zone panel in the Game scene.
/// When a card is dragged and released over it, the card gets played.
///
/// SCENE SETUP:
///   1. In the Hierarchy, find your play zone panel (e.g. "PlayZone" or the center area).
///   2. Make sure it has an Image component (even fully transparent — needed for raycasts).
///   3. Attach this CardDropZone script.
///   4. That's it — no Inspector wiring needed.
/// </summary>
[RequireComponent(typeof(Image))]
public class CardDropZone : MonoBehaviour,
    IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    // ── Static list so CardDragHandler can find all drop zones ────
    public static readonly List<CardDropZone> All = new List<CardDropZone>();

    [Header("Colors")]
    [Tooltip("Green tint shown on the zone while any card is being dragged.")]
    [SerializeField] Color highlightColor = new Color(0.25f, 0.85f, 0.35f, 0.45f);
    [Tooltip("Brighter tint when the card is hovering directly over the zone.")]
    [SerializeField] Color hoverColor     = new Color(0.20f, 1.00f, 0.30f, 0.70f);

    Image img;
    Color idleColor;   // captured from the Image so we never hide an existing background
    bool  isDragging;

    void Awake()
    {
        img = GetComponent<Image>();
        idleColor = img.color;     // keep whatever the panel already looks like at rest
        img.raycastTarget = true;  // must be on so the zone can catch the drop
    }

    void OnEnable()  { All.Add(this);    }
    void OnDisable() { All.Remove(this); }

    // ── Called by CardDragHandler when a drag starts/ends ─────────
    public static void HighlightAll(bool on)
    {
        foreach (var z in All) z.SetHighlight(on);
    }

    void SetHighlight(bool on)
    {
        isDragging = on;
        img.color  = on ? highlightColor : idleColor;
    }

    // ── IPointerEnterHandler — card is hovering directly above ────
    public void OnPointerEnter(PointerEventData e)
    {
        if (isDragging) img.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (isDragging) img.color = highlightColor;
    }

    // ── IDropHandler — card released over this zone ───────────────
    public void OnDrop(PointerEventData e)
    {
        img.color = idleColor;
        isDragging = false;

        // Find the CardDragHandler on the dragged object
        CardDragHandler dragger = e.pointerDrag?.GetComponent<CardDragHandler>();
        if (dragger == null) return;

        dragger.NotifyPlayed();
    }
}
