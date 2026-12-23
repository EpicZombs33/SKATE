using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shop bundles: one buy gives a set of items. The price drops for pieces you already own
/// (so you never pay twice), and a limited bundle only shows while its event runs
/// (or once you own it all).
/// </summary>
public static class ShopBundles
{
    class Bundle { public string[] pieces; public System.Func<bool> available; public string leaves; }

    static readonly Dictionary<string, Bundle> All = new Dictionary<string, Bundle>
    {
        { "bundle_xmas", new Bundle {
            pieces = new[] { "deck_holiday", "back_holiday", "hat_santa", "wheels_xmas", "trucks_xmas" },
            available = () => HolidayEvent.Active,
            leaves = null } },
    };

    public static bool IsBundle(ShopItem it) => it != null && All.ContainsKey(it.id);

    public static int Missing(ShopItem it)
    {
        if (!All.TryGetValue(it.id, out Bundle b)) return 0;
        int n = 0;
        foreach (string p in b.pieces) if (PlayerPrefs.GetInt("own_" + p, 0) != 1) n++;
        return n;
    }

    public static int PieceCount(ShopItem it) => All.TryGetValue(it.id, out Bundle b) ? b.pieces.Length : 0;
    public static bool OwnsAll(ShopItem it) => IsBundle(it) && Missing(it) == 0;

    /// <summary>Full price, minus the share of the pieces you already have (rounded to 50).</summary>
    public static int Price(ShopItem it)
    {
        int total = PieceCount(it);
        if (total == 0) return it.price;
        int p = Mathf.RoundToInt(it.price * Missing(it) / (float)total / 50f) * 50;
        return Mathf.Max(Missing(it) > 0 ? 50 : 0, p);
    }

    public static bool Visible(ShopItem it) =>
        All.TryGetValue(it.id, out Bundle b) && (OwnsAll(it) || b.available == null || b.available());

    public static string Leaves(ShopItem it) => All.TryGetValue(it.id, out Bundle b) ? (b.leaves ?? ShopCatalog.LeavesText()) : null;

    public static bool Buy(ShopItem it)
    {
        if (!All.TryGetValue(it.id, out Bundle b) || OwnsAll(it)) return false;
        int price = Price(it);
        if (!Economy.TrySpend(price)) return false;
        foreach (string p in b.pieces) ShopInventory.Give(p);
        PlayerPrefs.SetInt("own_" + it.id, 1);
        PlayerPrefs.Save();
        ShopInventory.OnChanged?.Invoke();
        AchievementManager.Instance?.OnShopPurchase();
        GameAnalytics.ShopPurchase(it.id, price);
        return true;
    }
}
