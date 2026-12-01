using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Applies the player's equipped shop cosmetics to the Game scene on load:
///   • Table theme  → the "Background" image (art from Resources/Tables, or a plain color)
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
        if (bg == null) return;
        Image img = bg.GetComponent<Image>();
        if (img == null) return;

        // Table art lives in Resources/Tables/<item id>.png. No art yet → plain color like before.
        Sprite art = Resources.Load<Sprite>("Tables/" + theme.id);
        if (art != null)
        {
            img.sprite = art;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            // fill the whole screen without stretching the pixel art (crops the edges on wide phones)
            AspectRatioFitter fit = bg.GetComponent<AspectRatioFitter>();
            if (fit == null) fit = bg.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = art.rect.width / art.rect.height;
        }
        else
        {
            img.sprite = null;
            img.color = theme.previewColor;
        }
    }

    void ApplyCardBack()
    {
        ShopItem back = ShopInventory.GetEquipped(ShopCategory.CardBack);
        if (back == null) return;
        Color color = back.previewColor;
        Sprite art = Resources.Load<Sprite>("ShopPreviews/" + back.id);   // real card back art (null = plain color)

        // Draw pile: cover the top card with a solid back (face-down look + bug fix)
        if (DrawPileUI.Instance != null && DrawPileUI.Instance.topCard != null)
        {
            ApplyBackOverlay(DrawPileUI.Instance.topCard, color, art);
            if (DrawPileUI.Instance.stackLayers != null)
                foreach (GameObject layer in DrawPileUI.Instance.stackLayers)
                    SetBack(layer, color, art);

            // Keep the count label on top of the new back
            if (DrawPileUI.Instance.countText != null)
                DrawPileUI.Instance.countText.transform.SetAsLastSibling();
        }

        // Discard pile: tint the face-down stack layers behind the face-up top card
        if (DiscardPileUI.Instance != null && DiscardPileUI.Instance.stackLayers != null)
        {
            foreach (GameObject layer in DiscardPileUI.Instance.stackLayers)
                SetBack(layer, color, art);
        }
    }

    // Ensures a full-rect "CardBackOverlay" image sits on top of the given card.
    void ApplyBackOverlay(GameObject card, Color color, Sprite art = null)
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
        img.sprite = art;
        img.color = art != null ? Color.white : color;

        overlay.transform.SetAsLastSibling(); // render above the (buggy) face-up content
    }

    // A face-down layer: the card back art if there is one, otherwise the plain back color.
    void SetBack(GameObject layer, Color color, Sprite art)
    {
        if (layer == null) return;
        Image img = layer.GetComponent<Image>();
        if (img == null) return;
        img.sprite = art;
        img.color = art != null ? Color.white : color;
    }
}
