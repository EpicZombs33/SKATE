using System;
using System.Collections.Generic;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// Real token pack purchases through Google Play (Unity In-App Purchasing 5).
///
/// - Loads the 4 packs from TokenStore.Packs (pack_s, pack_m, pack_l, pack_xl).
///   These IDs must match the one-time product IDs in Play Console exactly.
/// - Tokens are ONLY added after Google Play confirms the payment (OnPurchasePending).
/// - Unfinished purchases (game closed mid-purchase) are finished on the next launch.
/// - In the Unity editor, Unity's fake store simulates purchases so you can test on PC.
///
/// Other scripts use:
///   IAPManager.Instance.Buy(packId)       - start a purchase
///   IAPManager.Instance.PriceFor(pack)    - Google's local price, or the pack's label as fallback
///   IAPManager.OnStoreUpdated             - fires when prices load or a purchase finishes
/// </summary>
public class IAPManager : MonoBehaviour
{
    public static IAPManager Instance;
    public static event Action OnStoreUpdated;

    StoreController _store;
    readonly Dictionary<string, Product> _products = new Dictionary<string, Product>();

    public bool IsReady => _store != null && _products.Count > 0;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    async void Start()
    {
        try
        {
            await UnityServicesBoot.Ready();      // shared with GameAnalytics — never init twice

            _store = UnityIAPServices.StoreController();
            _store.OnStoreDisconnected  += d => Debug.LogWarning("IAP store disconnected: " + d.message);
            _store.OnProductsFetched    += OnProductsFetched;
            _store.OnProductsFetchFailed += f => Debug.LogWarning("IAP products failed to load: " + f.FailureReason);
            _store.OnStoreConnected     += () => Debug.Log("IAP store connected.");
            _store.OnPurchasesFetched   += o => { };   // pending ones arrive through OnPurchasePending
            _store.OnPurchasesFetchFailed += f => Debug.LogWarning("IAP couldn't load past purchases: " + f.Message);
            _store.OnPurchasePending    += OnPurchasePending;
            _store.OnPurchaseFailed     += OnPurchaseFailed;

            await _store.Connect();

            var defs = new List<ProductDefinition>();
            foreach (TokenPack p in TokenStore.Packs)
                defs.Add(new ProductDefinition(p.id, ProductType.Consumable));
            _store.FetchProducts(defs);
        }
        catch (Exception e)
        {
            Debug.LogWarning("IAP setup failed: " + e.Message);
        }
    }

    void OnProductsFetched(List<Product> products)
    {
        foreach (Product p in products)
            _products[p.definition.id] = p;

        Debug.Log("IAP ready: " + _products.Count + " token packs loaded.");
        _store.FetchPurchases();          // finish any purchase that was interrupted last time
        OnStoreUpdated?.Invoke();
    }

    public void Buy(string packId)
    {
        if (!IsReady || !_products.TryGetValue(packId, out Product product))
        {
            UIManager.Instance?.UpdateStatus("Store isn't available right now — try again in a moment.");
            Debug.LogWarning("IAP not ready, can't buy " + packId);
            return;
        }
        _store.PurchaseProduct(product);
    }

    public string PriceFor(TokenPack pack)
    {
        if (_products.TryGetValue(pack.id, out Product p) &&
            p.metadata != null && !string.IsNullOrEmpty(p.metadata.localizedPriceString))
            return p.metadata.localizedPriceString;
        return pack.priceLabel;
    }

    // Google Play took the payment: give the tokens, then tell Google we're done.
    void OnPurchasePending(PendingOrder order)
    {
        foreach (CartItem item in order.CartOrdered.Items())
        {
            string id = item.Product.definition.id;
            foreach (TokenPack pack in TokenStore.Packs)
            {
                if (pack.id != id) continue;
                Economy.Add(pack.tokens);
                Debug.Log("Purchase complete: +" + pack.tokens + " " + Economy.TokenName + " (" + id + ")");
                UIManager.Instance?.UpdateStatus("Thanks! +" + pack.tokens + " " + Economy.TokenName);
            }
        }
        _store.ConfirmPurchase(order);
        OnStoreUpdated?.Invoke();
    }

    void OnPurchaseFailed(FailedOrder order)
    {
        Debug.LogWarning("Purchase failed: " + order.FailureReason);
        if (order.FailureReason != PurchaseFailureReason.UserCancelled)
            UIManager.Instance?.UpdateStatus("Purchase didn't go through. You weren't charged.");
    }
}
