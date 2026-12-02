using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Your seat in the bottom-left corner: a ring with your avatar, with a small fan of your
/// equipped card backs behind it, matching the AI seats. Built by
/// Tools > Game Screen - 10 Player Seat. The avatar picture itself is set by LetterTrackerUI.
/// </summary>
public class PlayerSeat : MonoBehaviour
{
    public Image[] fanCards = new Image[3];

    void Start() { ApplyCardBack(); }
    void OnEnable() { ApplyCardBack(); }

    // Same art the AI fans use: Resources/ShopPreviews/<equipped card back id>
    public void ApplyCardBack()
    {
        ShopItem item = ShopInventory.GetEquipped(ShopCategory.CardBack);
        Sprite back = item != null ? Resources.Load<Sprite>("ShopPreviews/" + item.id) : null;
        if (back == null) return;
        foreach (var img in fanCards)
        {
            if (img == null) continue;
            img.sprite = back; img.color = Color.white; img.preserveAspect = true;
        }
    }
}
