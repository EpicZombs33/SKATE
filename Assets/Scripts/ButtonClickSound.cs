using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Added to each button by ButtonClicks: plays the click when the button is tapped.</summary>
public class ButtonClickSound : MonoBehaviour, IPointerClickHandler
{
    Button button;
    void Awake() { button = GetComponent<Button>(); }
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        if (button != null && !button.IsInteractable()) return;
        ButtonClicks.PlayClick();
    }
}
