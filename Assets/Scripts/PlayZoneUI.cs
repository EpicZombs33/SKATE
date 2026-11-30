using UnityEngine;
using TMPro;

public class PlayZoneUI : MonoBehaviour
{
    public static PlayZoneUI Instance;

    [Tooltip("The TMP text in your play zone — shows last trick played AND active obstacles")]
    public TextMeshProUGUI lastPlayedText;

    void Awake()
    {
        Instance = this;
    }

    public void UpdateLastPlayed(CardData card)
    {
        if (lastPlayedText == null) return;

        if (card == null)
        {
            lastPlayedText.text = "No card played yet";
            return;
        }

        string colorHex = GetCardColor(card.cardType);
        lastPlayedText.text = "<color=" + colorHex + ">" + card.cardName + "</color>" +
                              "\n<size=24>" + card.cardType.ToString() + "</size>";
    }

    // Replaces the last-played display with a persistent obstacle banner until ClearObstacle is called
    public void ShowObstacle(string obstacleName, string playerName)
    {
        if (lastPlayedText == null) return;

        string hint = obstacleName == "Police"
            ? "Use <b>Break the Law</b> to counter!"
            : "Only <b>Recovery</b> cards can help!";

        lastPlayedText.text = "<color=#FF4444><b>" + obstacleName.ToUpper() + "</b></color>" +
                              "\n<size=22>played by " + playerName + "</size>" +
                              "\n<size=20><color=#FFCC00>" + hint + "</color></size>";
    }

    public void ClearObstacle()
    {
        ClearPlayZone();
    }

    public void ClearPlayZone()
    {
        if (lastPlayedText != null)
            lastPlayedText.text = "No card played yet";
    }

    string GetCardColor(CardType type)
    {
        switch (type)
        {
            case CardType.Trick:    return "#3399FF";
            case CardType.Obstacle: return "#FF4444";
            case CardType.Recovery: return "#44FF44";
            case CardType.Special:  return "#FFCC00";
            default:                return "#FFFFFF";
        }
    }
}
