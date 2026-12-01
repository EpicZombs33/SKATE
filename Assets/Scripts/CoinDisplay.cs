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
    public bool numberOnly = false;   // true = just "180" (the coin icon says what it is)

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
        if (text != null) text.text = numberOnly ? Economy.Coins.ToString() : Economy.Coins + " " + Economy.TokenName;
    }
}
