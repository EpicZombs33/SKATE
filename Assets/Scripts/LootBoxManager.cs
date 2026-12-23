using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loot Box — spend tokens to win a random cosmetic you don't own yet.
/// If everything is owned, grants 100 consolation tokens instead.
/// Call LootBoxManager.Open() and check the returned result.
/// </summary>
public static class LootBoxManager
{
    public const int Cost = 200;

    public struct OpenResult
    {
        public bool consolation;    // true = owned everything, got tokens instead
        public ShopItem prize;      // the item won (null when consolation)
        public int consolationAmt;  // tokens given when consolation
    }

    // Free boxes (Tour rewards). Used before any tokens are spent.
    const string FreeKey = "lootbox_free";
    public static int FreeBoxes => PlayerPrefs.GetInt(FreeKey, 0);
    public static void AddFreeBox(int n)
    {
        PlayerPrefs.SetInt(FreeKey, FreeBoxes + Mathf.Max(0, n));
        PlayerPrefs.Save();
    }

    public static bool CanOpen() => FreeBoxes > 0 || Economy.Coins >= Cost;

    public static OpenResult Open()
    {
        if (FreeBoxes > 0)
        {
            PlayerPrefs.SetInt(FreeKey, FreeBoxes - 1);
            PlayerPrefs.Save();
        }
        else if (!Economy.TrySpend(Cost))
            return new OpenResult { consolation = true, consolationAmt = 0 };

        var candidates = GetCandidates();

        // Consolation prize — already own everything
        if (candidates.Count == 0)
        {
            int bonus = 100;
            Economy.Add(bonus);
            return new OpenResult { consolation = true, consolationAmt = bonus };
        }

        ShopItem prize = candidates[Random.Range(0, candidates.Count)];
        ShopInventory.Give(prize.id);
        // NOT auto-equipped — LootBoxUI asks the player first.

        // Track stat + fire achievements
        int total = PlayerPrefs.GetInt("stat_lootboxes", 0) + 1;
        PlayerPrefs.SetInt("stat_lootboxes", total);
        PlayerPrefs.Save();
        AchievementManager.Instance?.OnLootBoxOpened(total);
        GameAnalytics.LootBoxOpened(total);

        return new OpenResult { consolation = false, prize = prize };
    }

    /// <summary>All non-free, non-consumable items the player doesn't own yet.
    /// Each one has an equal chance of being picked.</summary>
    public static List<ShopItem> GetCandidates()
    {
        var candidates = new List<ShopItem>();
        foreach (ShopItem item in ShopCatalog.All)
        {
            if (item.price == 0)    continue;   // skip free defaults
            if (item.consumable)    continue;   // skip power-ups
            if (item.category == ShopCategory.Bundle) continue;   // bundles are bought, not won
            if (item.category == ShopCategory.CardTheme) continue;   // card themes are out of the shop for now
            if (ShopCatalog.IsSeasonOver(item)) continue;           // Christmas decks after Jan 4
            if (ShopCatalog.IsExclusive(item)) continue;   // testers-only reward
            if (ShopInventory.IsOwned(item)) continue;
            candidates.Add(item);
        }
        return candidates;
    }

    /// <summary>How many different items the next box could give.</summary>
    public static int RemainingCount() => GetCandidates().Count;

    public static int TotalOpened() => PlayerPrefs.GetInt("stat_lootboxes", 0);
}
