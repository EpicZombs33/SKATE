using UnityEngine;
using TMPro;

/// <summary>
/// Shows the current coin balance and keeps itself in sync via Economy.OnCoinsChanged.
/// Put it on any TMP text (or assign one).
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class CoinDisplay : MonoBehaviour
{
    public TMP_Text text;

    void Awake()
    {
        if (text == null) text = GetComponent<TMP_Text>();
    }

    void OnEnable()
    {
        Economy.OnCoinsChanged += Set;
        Refresh();
    }

    void OnDisable()
    {
        Economy.OnCoinsChanged -= Set;
    }

    void Set(int coins) => Refresh();

    void Refresh()
    {
        if (text != null) text.text = Economy.Coins + " " + Economy.TokenName;
    }
}
