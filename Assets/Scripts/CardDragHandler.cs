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
    Quaternion originalRot;
    bool      cardWasPlayed;   // true once the play was accepted by HandUIManager
    bool      dragging;        // between OnBeginDrag and OnEndDrag
    float     strandedTime;    // how long the card has sat on the drag layer with no drag going on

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
        dragging = true;
        strandedTime = 0f;

        // Save original layout position so we can snap back
        originalParent = transform.parent;
        originalIndex  = transform.GetSiblingIndex();
        originalPos    = rt.anchoredPosition;
        originalRot    = rt.localRotation;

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
        dragging = false;
        CardHoverEffect.ClearTouchHovers();   // neighbours the finger slid over shouldn't stay popped up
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

        // Near-miss rescue. OnDrop only fires when the FINGER is inside the zone, but the finger
        // sits under the card and can't see it, so players aim the card and release just outside.
        // If the card itself landed on (or close to) a zone, count it as played.
        if (NearDropZone())
        {
            NotifyPlayed();
            if (cardWasPlayed) return;
        }

        // Not dropped on the discard pile (or the play was rejected) — snap back to hand
        transform.SetParent(originalParent, worldPositionStays: false);
        transform.SetSiblingIndex(originalIndex);
        rt.anchoredPosition = originalPos;
        rt.localRotation = originalRot;

        if (hoverEffect != null) hoverEffect.enabled = true;
    }

    // Safety net: if a card is ever left on the drag layer (the drag got cut off, e.g. by the
    // pause menu or the hand refreshing mid-drag), it would draw on top of everything — even
    // the pause menu. Put it back in the hand, or remove it if it was already played.
    void Update()
    {
        if (dragging || dragLayer == null || transform.parent != dragLayer) { strandedTime = 0f; return; }
        strandedTime += Time.unscaledDeltaTime;
        if (strandedTime < 0.5f) return;   // give a played card a moment to be cleaned up normally

        CardDropZone.HighlightAll(false);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        if (hoverEffect != null) hoverEffect.enabled = true;
        if (cardWasPlayed || originalParent == null) { Destroy(gameObject); return; }
        transform.SetParent(originalParent, worldPositionStays: false);
        transform.SetSiblingIndex(Mathf.Min(originalIndex, originalParent.childCount - 1));
        rt.anchoredPosition = originalPos;
        rt.localRotation = originalRot;
    }

    // If the card gets switched off mid-drag (no OnEndDrag), make sure the safety net can run.
    void OnDisable() { dragging = false; }

    // Called by CardDropZone.OnDrop when the card is released over the discard pile.
    public void NotifyPlayed()
    {
        CardData data = cardDisplay?.GetCardData();
        cardWasPlayed = data != null &&
                        HandUIManager.Instance != null &&
                        HandUIManager.Instance.OnCardSelected(data, transform.position);
    }

    // ── Drag layer setup ──────────────────────────────────────────
    /// <summary>True when the card's middle sits on a drop zone, or within a card's-width margin
    /// of one. Gives the drop a forgiving target without making the zone look bigger.</summary>
    bool NearDropZone()
    {
        Rect card = WorldRect(rt);
        Vector2 middle = card.center;
        float mx = card.width * 0.35f, my = card.height * 0.35f;

        foreach (var z in CardDropZone.All)
        {
            if (z == null || !z.isActiveAndEnabled) continue;
            Rect r = WorldRect((RectTransform)z.transform);
            if (middle.x >= r.xMin - mx && middle.x <= r.xMax + mx &&
                middle.y >= r.yMin - my && middle.y <= r.yMax + my) return true;
        }
        return false;
    }

    static readonly Vector3[] _corners = new Vector3[4];
    static Rect WorldRect(RectTransform t)
    {
        t.GetWorldCorners(_corners);
        return new Rect(_corners[0].x, _corners[0].y,
                        _corners[2].x - _corners[0].x, _corners[2].y - _corners[0].y);
    }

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
