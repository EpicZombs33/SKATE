using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the player's equipped shop cosmetics to the Game scene on load:
///   • Table theme  → the "Background" image color
///   • Card back    → a solid back over the draw pile's top card (also fixes the
///                    draw-pile-showing-face-up bug) + the discard pile's face-down
///                    stack layers
///
/// (Card theme and tracker skin are read directly by CardDisplay and
///  LetterTrackerUI, so they don't need anything here.)
///
/// Put one of these anywhere in the Game scene — Tools > Add Cosmetics Applier.
/// </summary>
public class CosmeticsApplier : MonoBehaviour
{
    void Start()
    {
        Apply();
    }

    public void Apply()
    {
        ApplyTableTheme();
        ApplyCardBack();
    }

    void ApplyTableTheme()
    {
        ShopItem theme = ShopInventory.GetEquipped(ShopCategory.TableTheme);
        if (theme == null) return;

        GameObject bg = GameObject.Find("Background");
        if (bg != null)
        {
            Image img = bg.GetComponent<Image>();
            if (img != null) img.color = theme.previewColor;
        }
    }

    void ApplyCardBack()
    {
        ShopItem back = ShopInventory.GetEquipped(ShopCategory.CardBack);
        if (back == null) return;
        Color color = back.previewColor;

        // Draw pile: cover the top card with a solid back (face-down look + bug fix)
        if (DrawPileUI.Instance != null && DrawPileUI.Instance.topCard != null)
        {
            ApplyBackOverlay(DrawPileUI.Instance.topCard, color);

            // Keep the count label on top of the new back
            if (DrawPileUI.Instance.countText != null)
                DrawPileUI.Instance.countText.transform.SetAsLastSibling();
        }

        // Discard pile: tint the face-down stack layers behind the face-up top card
        if (DiscardPileUI.Instance != null && DiscardPileUI.Instance.stackLayers != null)
        {
            foreach (GameObject layer in DiscardPileUI.Instance.stackLayers)
            {
                if (layer == null) continue;
                Image img = layer.GetComponent<Image>();
                if (img != null) img.color = color;
            }
        }
    }

    // Ensures a full-rect "CardBackOverlay" image sits on top of the given card.
    void ApplyBackOverlay(GameObject card, Color color)
    {
        Transform existing = card.transform.Find("CardBackOverlay");
        GameObject overlay = existing != null
            ? existing.gameObject
            : new GameObject("CardBackOverlay", typeof(RectTransform));

        if (existing == null)
            overlay.transform.SetParent(card.transform, false);

        RectTransform rt = overlay.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        Image img = overlay.GetComponent<Image>();
        if (img == null) img = overlay.AddComponent<Image>();
        img.color = color;

        overlay.transform.SetAsLastSibling(); // render above the (buggy) face-up content
    }
}
