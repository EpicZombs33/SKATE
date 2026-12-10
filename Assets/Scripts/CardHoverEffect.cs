using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hand-card juice: the card scales up when hovered and presses in when clicked.
/// Uses scale only (never position), so it works correctly inside a layout group —
/// layout groups drive child positions but leave scale alone.
///
/// Added at runtime by HandUIManager to each dealt card, so no prefab setup needed.
/// </summary>
public class CardHoverEffect : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("Scale multiplier while hovered.")]
    public float hoverScale = 1.12f;
    [Tooltip("Scale multiplier while the mouse button is held down.")]
    public float pressScale = 1.04f;
    [Tooltip("How fast the card eases toward its target scale.")]
    public float speed = 14f;

    RectTransform rt;
    [HideInInspector] public Vector3 baseScale = Vector3.one;   // HandUIManager updates it when the highlight changes
    float   target = 1f;
    bool    hovering;
    bool    ready;

    /// <summary>True while the pointer / finger is on this card (HandFanLayout pops it up).</summary>
    public bool IsHovering => hovering;

    // On a phone, dragging a card across its neighbours "enters" them, but lifting the finger
    // only tells the card you started on. The neighbour (often a duplicate sitting right next
    // to it) was left thinking it was still touched and stayed popped up. Track touch hovers
    // so they can be cleared when a drag/play ends. Mouse hover (editor) is left alone.
    static readonly System.Collections.Generic.HashSet<CardHoverEffect> all =
        new System.Collections.Generic.HashSet<CardHoverEffect>();
    bool hoveredByTouch;

    void OnEnable()  { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    /// <summary>Drops any touch "hover" left behind on hand cards.</summary>
    public static void ClearTouchHovers()
    {
        foreach (var h in all)
            if (h != null && h.hoveredByTouch) { h.hovering = false; h.hoveredByTouch = false; h.target = 1f; }
    }

    void Start()
    {
        rt = (RectTransform)transform;
        baseScale = rt.localScale;   // respect any highlight scale already applied this frame
        ready = true;
    }

    public void OnPointerEnter(PointerEventData e) { hovering = true;  hoveredByTouch = e.pointerId >= 0; target = hoverScale; }
    public void OnPointerExit (PointerEventData e) { hovering = false; hoveredByTouch = false; target = 1f; }
    public void OnPointerDown (PointerEventData e) { target = pressScale; }
    public void OnPointerUp   (PointerEventData e)
    {
        // a finger lifting off the screen means the card is no longer touched (touch ids are 0+, mouse is negative)
        if (e.pointerId >= 0) { hovering = false; hoveredByTouch = false; }
        target = hovering ? hoverScale : 1f;
    }

    void Update()
    {
        if (!ready) return;
        rt.localScale = Vector3.Lerp(rt.localScale, baseScale * target, Time.deltaTime * speed);
    }
}
