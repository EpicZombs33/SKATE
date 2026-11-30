using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Shows the last card played by any player as a live card visual.
///
/// SCENE SETUP:
///   1. Create an empty GameObject in Canvas called "LastPlayedPanel".
///   2. Set its size to 160 x 260.
///   3. Add a TMP_Text child called "PlayerNameText" — anchor top-center,
///      Pos Y = 0, Height = 28, font size 12, center aligned.
///   4. Attach this script to LastPlayedPanel.
///   5. Assign cardPrefab and playerNameText in the Inspector.
///   NO other children needed — the card is spawned automatically.
/// </summary>
public class LastPlayedUI : MonoBehaviour
{
    public static LastPlayedUI Instance;

    [Header("References")]
    public GameObject cardPrefab;
    public TMP_Text   playerNameText;

    private GameObject cardInstance;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void ShowCard(CardData card, string playerName)
    {
        gameObject.SetActive(true);

        if (cardInstance == null && cardPrefab != null)
        {
            cardInstance = Instantiate(cardPrefab, transform);

            // Disable click so it can't be played from the display
            Button btn = cardInstance.GetComponent<Button>();
            if (btn != null) btn.enabled = false;

            // Center the card below the name label
            RectTransform rt = cardInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -16f); // shift down to leave room for label
                rt.sizeDelta = new Vector2(130f, 200f);
            }
        }

        if (cardInstance != null)
        {
            CardDisplay display = cardInstance.GetComponent<CardDisplay>();
            if (display != null) display.SetCard(card);
        }

        if (playerNameText != null)
        {
            playerNameText.enableAutoSizing = false;
            playerNameText.fontSize         = 20;
            playerNameText.text             = playerName + " played:";
        }
    }
}
