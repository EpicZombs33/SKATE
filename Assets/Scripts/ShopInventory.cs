using UnityEngine;

/// <summary>
/// Tracks which shop items the player owns and which is equipped per category.
/// Saved to PlayerPrefs. Free items (price 0) are always owned, and the first
/// item in each category is the default equipped one until the player picks another.
/// </summary>
public static class ShopInventory
{
    /// <summary>Fired when ownership or equipped selection changes.</summary>
    public static System.Action OnChanged;

    // ── Ownership ──────────────────────────────────────────────────
    public static bool IsOwned(ShopItem item)
    {
        if (item == null) return false;
        if (item.price <= 0) return true;                  // free = always owned
        return PlayerPrefs.GetInt("own_" + item.id, 0) == 1;
    }

    /// <summary>Buy the item. Returns false if already owned or can't afford it.</summary>
    public static bool Buy(ShopItem item)
    {
        if (item == null || IsOwned(item)) return false;
        if (!Economy.TrySpend(item.price)) return false;
        PlayerPrefs.SetInt("own_" + item.id, 1);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        AchievementManager.Instance?.OnShopPurchase();
        GameAnalytics.ShopPurchase(item.id, item.price);
        return true;
    }

    /// <summary>Grant an item for free (loot box prize, promo, etc.). No-op if already owned.</summary>
    public static bool Give(string id)
    {
        if (PlayerPrefs.GetInt("own_" + id, 0) == 1) return false;
        PlayerPrefs.SetInt("own_" + id, 1);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    // ── Consumables (power-ups: a stash count, not owned/equipped) ──
    public static int GetCount(string id) => PlayerPrefs.GetInt("cnt_" + id, 0);

    public static bool BuyConsumable(ShopItem item)
    {
        if (item == null) return false;
        if (!Economy.TrySpend(item.price)) return false;
        PlayerPrefs.SetInt("cnt_" + item.id, GetCount(item.id) + 1);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Add free power-ups to the stash (Tour rewards, etc.).</summary>
    public static void AddConsumable(string id, int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt("cnt_" + id, GetCount(id) + amount);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    /// <summary>Consume one. Returns false if the stash is empty.</summary>
    public static bool UseConsumable(string id)
    {
        int c = GetCount(id);
        if (c <= 0) return false;
        PlayerPrefs.SetInt("cnt_" + id, c - 1);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    // ── Equipping (one per category) ───────────────────────────────
    static string EquipKey(ShopCategory c) => "equip_" + (int)c;

    public static bool IsEquipped(ShopItem item)
    {
        if (item == null) return false;
        string equipped = PlayerPrefs.GetString(EquipKey(item.category), "");
        if (string.IsNullOrEmpty(equipped))
            return DefaultId(item.category) == item.id;     // nothing chosen → default counts as equipped
        return equipped == item.id;
    }

    public static void Equip(ShopItem item)
    {
        if (item == null || !IsOwned(item)) return;
        PlayerPrefs.SetString(EquipKey(item.category), item.id);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    /// <summary>The item currently equipped in a category (falls back to the default).</summary>
    public static ShopItem GetEquipped(ShopCategory category)
    {
        string id = PlayerPrefs.GetString(EquipKey(category), "");
        foreach (ShopItem it in ShopCatalog.All)
            if (it.category == category && it.id == id)
                return it;
        return DefaultItem(category);
    }

    static ShopItem DefaultItem(ShopCategory category)
    {
        foreach (ShopItem it in ShopCatalog.All)
            if (it.category == category) return it;          // first listed = default
        return null;
    }

    static string DefaultId(ShopCategory category)
    {
        ShopItem d = DefaultItem(category);
        return d != null ? d.id : "";
    }
}
