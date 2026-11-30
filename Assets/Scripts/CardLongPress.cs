using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// "Press and hold to read" — long-pressing a hand card pops up a big copy in the
/// center of the screen so it's readable on a phone. Added at runtime by HandUIManager.
///
/// Important: this is PURELY visual. It never disables or interferes with the drag
/// handler — an earlier version did and that broke dragging (cards vanished on release).
///   • hold still ~0.35s → show the big preview; release hides it.
///   • move (a real drag) → the preview is dismissed and the card drags/plays normally.
/// </summary>
public class CardLongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler
{
    const float HoldTime = 0.35f;

    float downTime;
    bool  pressing, shown;
    static GameObject preview;

    void Start()
    {
        // Keep tiny finger jitter from registering as a drag, so "hold to read" works on touch.
        if (EventSystem.current != null)
            EventSystem.current.pixelDragThreshold =
                Mathf.Max(EventSystem.current.pixelDragThreshold, 30);
    }

    public void OnPointerDown(PointerEventData e) { pressing = true; shown = false; downTime = Time.unscaledTime; }
    public void OnPointerUp(PointerEventData e)   { Cancel(); }
    public void OnBeginDrag(PointerEventData e)   { Cancel(); }   // a real drag = play, not read

    void Update()
    {
        if (pressing && !shown && Time.unscaledTime - downTime >= HoldTime)
        {
            ShowPreview();
            shown = true;
        }
    }

    void OnDisable() { Cancel(); }

    void Cancel()
    {
        pressing = false;
        if (shown) HidePreview();
        shown = false;
    }

    void ShowPreview()
    {
        CardDisplay disp = GetComponent<CardDisplay>();
        if (disp == null || HandUIManager.Instance == null || HandUIManager.Instance.cardPrefab == null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        while (canvas != null && !canvas.isRootCanvas && canvas.transform.parent != null)
            canvas = canvas.transform.parent.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        HidePreview();

        preview = Instantiate(HandUIManager.Instance.cardPrefab, canvas.transform);
        preview.name = "_CardPreview";

        CardDisplay pd = preview.GetComponent<CardDisplay>();
        if (pd != null) pd.SetCard(disp.GetCardData());

        Button btn = preview.GetComponent<Button>();
        if (btn != null) btn.enabled = false;
        CanvasGroup cg = preview.GetComponent<CanvasGroup>();
        if (cg == null) cg = preview.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        RectTransform rt = preview.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 60f);
        rt.localScale = Vector3.one * 2.8f;
        preview.transform.SetAsLastSibling();
    }

    void HidePreview()
    {
        if (preview != null) Destroy(preview);
        preview = null;
    }
}
