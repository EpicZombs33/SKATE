/// <summary>
/// Buyable Skate Token packs (real-money style). For now these are granted
/// instantly by TokenStoreUI (a demo store) — no real charge. When you wire real
/// Unity IAP later, the priceLabel becomes the store-localized price and the grant
/// happens in the purchase-success callback.
/// </summary>
public class TokenPack
{
    public readonly string id;
    public readonly int    tokens;
    public readonly string priceLabel;   // shown on the buy button, e.g. "$0.99"
    public readonly string bonusLabel;   // optional tag, e.g. "+20% BONUS" / "BEST VALUE"

    public TokenPack(string id, int tokens, string priceLabel, string bonusLabel = "")
    {
        this.id = id;
        this.tokens = tokens;
        this.priceLabel = priceLabel;
        this.bonusLabel = bonusLabel;
    }
}

public static class TokenStore
{
    public static readonly TokenPack[] Packs =
    {
        new TokenPack("pack_s",  250,  "$0.99"),
        new TokenPack("pack_m",  800,  "$2.99", "POPULAR"),
        new TokenPack("pack_l",  1500, "$4.99", "BEST VALUE"),
        new TokenPack("pack_xl", 3500, "$9.99", "+40% BONUS"),
    };
}
