using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Drag-and-drop for hand cards.
/// Attach to each card (HandUIManager does it at runtime — no prefab change needed).
///
/// FLOW:
///   BeginDrag  — lift card onto a top-level drag layer so it renders over everything.
///   Drag       — card follows the pointer.
///   EndDrag    — if released over a CardDropZone, play the card; otherwise snap back.
/// </summary>
[RequireComponent(typeof(CardDisplay))]
public class CardDragHandler : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // ── Drag-layer singleton ──────────────────────────────────────
    static RectTransform dragLayer;

    // ── Cached references ─────────────────────────────────────────
    CardDisplay      cardDisplay;
    CardHoverEffect  hoverEffect;
    CanvasGroup canvasGroup;
    RectTransform    rt;
    Canvas           rootCanvas;

    // ── Saved pre-drag state ──────────────────────────────────────
    Transform originalParent;
    int       originalIndex;
    Vector2   originalPos;
    bool      cardWasPlayed;   // true once the play was accepted by HandUIManager

    void Awake()
    {
        rt          = (RectTransform)transform;
        cardDisplay = GetComponent<CardDisplay>();
        hoverEffect = GetComponent<CardHoverEffect>();

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Walk up to find the true root canvas
        Canvas c = GetComponentInParent<Canvas>();
        while (c != null && !c.isRootCanvas)
            c = c.transform.parent?.GetComponentInParent<Canvas>();
        rootCanvas = c;
    }

    // ── IBeginDragHandler ─────────────────────────────────────────
    public void OnBeginDrag(PointerEventData e)
    {
        cardWasPlayed = false;

        // Save original layout position so we can snap back
        originalParent = transform.parent;
        originalIndex  = transform.GetSiblingIndex();
        originalPos    = rt.anchoredPosition;

        // Move onto drag layer — renders above all other UI
        EnsureDragLayer();
        transform.SetParent(dragLayer, worldPositionStays: true);
        rt.localRotation = Quaternion.identity;   // straighten a fanned card while dragging

        // Semi-transparent + let raycasts pass through to the drop zone below
        canvasGroup.alpha          = 0.82f;
        canvasGroup.blocksRaycasts = false;

        // Pause hover animation
        if (hoverEffect != null) hoverEffect.enabled = false;

        // Tell drop zones to light up
        CardDropZone.HighlightAll(true);
    }

    // ── IDragHandler ──────────────────────────────────────────────
    public void OnDrag(PointerEventData e)
    {
        // Convert screen-space pointer to the root canvas's local space
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)rootCanvas.transform,
            e.position,
            rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : e.pressEventCamera,
            out Vector2 local);

        rt.localPosition = local;
    }

    // ── IEndDragHandler ───────────────────────────────────────────
    public void OnEndDrag(PointerEventData e)
    {
        CardDropZone.HighlightAll(false);

        canvasGroup.alpha          = 1f;
        canvasGroup.blocksRaycasts = true;

        // Played only if released over the discard-pile drop zone, which fired
        // OnDrop → NotifyPlayed *before* this runs. Anywhere else: snap back.
        if (cardWasPlayed)
        {
            // HandUIManager.RefreshHand() will destroy this object shortly — nothing to do
            return;
        }

        // Not dropped on the discard pile (or the play was rejected) — snap back to hand
        transform.SetParent(originalParent, worldPositionStays: false);
        transform.SetSiblingIndex(originalIndex);
        rt.anchoredPosition = originalPos;

        if (hoverEffect != null) hoverEffect.enabled = true;
    }

    // Called by CardDropZone.OnDrop when the card is released over the discard pile.
    public void NotifyPlayed()
    {
        CardData data = cardDisplay?.GetCardData();
        cardWasPlayed = data != null &&
                        HandUIManager.Instance != null &&
                        HandUIManager.Instance.OnCardSelected(data, transform.position);
    }

    // ── Drag layer setup ──────────────────────────────────────────
    void EnsureDragLayer()
    {
        if (dragLayer != null && dragLayer.parent == rootCanvas.transform) return;

        GameObject go = new GameObject("DragLayer", typeof(RectTransform));
        go.transform.SetParent(rootCanvas.transform, false);
        RectTransform drt = go.GetComponent<RectTransform>();
        drt.anchorMin = Vector2.zero;
        drt.anchorMax = Vector2.one;
        drt.offsetMin = drt.offsetMax = Vector2.zero;
        go.transform.SetAsLastSibling();   // always on top
        dragLayer = drt;
    }
}
