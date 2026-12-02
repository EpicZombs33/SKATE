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

    void Start()
    {
        rt = (RectTransform)transform;
        baseScale = rt.localScale;   // respect any highlight scale already applied this frame
        ready = true;
    }

    public void OnPointerEnter(PointerEventData e) { hovering = true;  target = hoverScale; }
    public void OnPointerExit (PointerEventData e) { hovering = false; target = 1f; }
    public void OnPointerDown (PointerEventData e) { target = pressScale; }
    public void OnPointerUp   (PointerEventData e)
    {
        // a finger lifting off the screen means the card is no longer touched (touch ids are 0+, mouse is negative)
        if (e.pointerId >= 0) hovering = false;
        target = hovering ? hoverScale : 1f;
    }

    void Update()
    {
        if (!ready) return;
        rt.localScale = Vector3.Lerp(rt.localScale, baseScale * target, Time.deltaTime * speed);
    }
}
