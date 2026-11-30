using UnityEngine;

/// <summary>
/// The player's coin wallet. Static + PlayerPrefs so coins persist across scenes
/// and app restarts. Subscribe to OnCoinsChanged to keep UI labels in sync.
///
///   Economy.Coins                 // read balance
///   Economy.Add(50);              // earn coins
///   if (Economy.TrySpend(120)) {  // buy something (false if too poor)
///       ...
///   }
/// </summary>
public static class Economy
{
    /// <summary>Display name for the currency, shown in all UI.</summary>
    public const string TokenName = "Skate Tokens";

    const string CoinsKey = "skate_coins";

    /// <summary>Fired whenever the balance changes. Argument = new balance.</summary>
    public static System.Action<int> OnCoinsChanged;

    public static int Coins
    {
        get => PlayerPrefs.GetInt(CoinsKey, 0);
        private set
        {
            PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
            PlayerPrefs.Save();
        }
    }

    /// <summary>Add earned coins. Ignored if amount &lt;= 0.</summary>
    public static void Add(int amount)
    {
        if (amount <= 0) return;
        Coins += amount;
        OnCoinsChanged?.Invoke(Coins);
    }

    /// <summary>Spend coins. Returns false (and changes nothing) if you can't afford it.</summary>
    public static bool TrySpend(int amount)
    {
        if (amount <= 0 || Coins < amount) return false;
        Coins -= amount;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

#if UNITY_EDITOR
    // Handy for testing in the editor: Tools > Economy menu items live in EconomyDebug.cs
    public static void DebugSet(int amount)
    {
        Coins = amount;
        OnCoinsChanged?.Invoke(Coins);
    }
#endif
}
