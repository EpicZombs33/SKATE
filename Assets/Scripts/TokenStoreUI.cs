using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// "Get Skate Tokens" store. Lists the token packs with Google Play prices and sends
/// purchases to IAPManager, which adds the tokens only after Google confirms payment.
/// The first row is a free "watch an ad" option (AdsManager).
/// </summary>
public class TokenStoreUI : MonoBehaviour
{
    public GameObject panel;
    public Transform  contentParent;   // holds the pack rows
    public GameObject entryPrefab;     // row template (kept, never destroyed)
    public TMP_Text   balanceText;     // optional balance shown on the panel
    public GameObject openButton;      // the GET TOKENS button (hidden while open)

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()  { Economy.OnCoinsChanged += OnCoins; IAPManager.OnStoreUpdated += OnStoreUpdated; }
    void OnDisable() { Economy.OnCoinsChanged -= OnCoins; IAPManager.OnStoreUpdated -= OnStoreUpdated; }

    // Prices loaded or a purchase finished: refresh the rows if the store is open.
    void OnStoreUpdated()
    {
        UpdateBalance();
        if (panel != null && panel.activeSelf) Build();
    }
    void OnCoins(int c)
    {
        UpdateBalance();
        if (panel != null && panel.activeSelf) Build();   // refresh rows after an ad reward
    }

    public void Open()
    {
        if (panel != null) panel.SetActive(true);
        UpdateBalance();
        Build();
        if (openButton != null) openButton.SetActive(false);
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);
    }

    void UpdateBalance()
    {
        if (balanceText != null) balanceText.text = "Balance: " + Economy.Coins + " " + Economy.TokenName;
    }

    void Build()
    {
        if (contentParent == null || entryPrefab == null) return;

        entryPrefab.SetActive(false);
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            GameObject child = contentParent.GetChild(i).gameObject;
            if (child == entryPrefab) continue;
            Destroy(child);
        }

        // Free tokens for watching a rewarded ad (first row)
        GameObject adRow = Instantiate(entryPrefab, contentParent);
        adRow.SetActive(true);
        ConfigureAdRow(adRow);

        foreach (TokenPack p in TokenStore.Packs)
        {
            GameObject row = Instantiate(entryPrefab, contentParent);
            row.SetActive(true);
            Configure(row, p);
        }

        if (contentParent is RectTransform crt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
    }

    void Configure(GameObject row, TokenPack p)
    {
        SetText(row, "Amount", p.tokens + " " + Economy.TokenName);
        SetText(row, "Bonus", p.bonusLabel);

        Transform btnT = row.transform.Find("BuyButton");
        Button   btn = btnT != null ? btnT.GetComponent<Button>() : null;
        TMP_Text lbl = btnT != null ? btnT.GetComponentInChildren<TMP_Text>() : null;
        if (lbl != null) lbl.text = IAPManager.Instance != null ? IAPManager.Instance.PriceFor(p) : p.priceLabel;
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            TokenPack captured = p;
            btn.onClick.AddListener(() => Purchase(captured));
        }
    }

    // The "watch an ad" row: same template as the packs, but the button plays a rewarded ad.
    void ConfigureAdRow(GameObject row)
    {
        int amount = AdsManager.Instance != null ? AdsManager.Instance.rewardAmount : 150;
        SetText(row, "Amount", amount + " " + Economy.TokenName);
        SetText(row, "Bonus", "WATCH AD");

        bool ready = AdsManager.Instance != null && AdsManager.Instance.IsReady();

        Transform btnT = row.transform.Find("BuyButton");
        Button   btn = btnT != null ? btnT.GetComponent<Button>() : null;
        TMP_Text lbl = btnT != null ? btnT.GetComponentInChildren<TMP_Text>() : null;
        if (lbl != null) lbl.text = ready ? "FREE" : "WAIT";
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.interactable = ready;
            btn.onClick.AddListener(() =>
            {
                AdsManager.Instance.ShowRewardedAd();
                Build();   // refresh so the button switches to WAIT during the cooldown
            });
        }
    }

    /// <summary>
    /// Starts a real Google Play purchase. Tokens are added by IAPManager only after
    /// Google confirms the payment, never here.
    /// </summary>
    public void Purchase(TokenPack pack)
    {
        if (IAPManager.Instance == null)
        {
            UIManager.Instance?.UpdateStatus("Store isn't available right now — try again in a moment.");
            Debug.LogWarning("No IAPManager in the scene — add it to MainMenu.");
            return;
        }
        IAPManager.Instance.Buy(pack.id);
    }

    void SetText(GameObject row, string childName, string value)
    {
        Transform t = row.transform.Find(childName);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = value;
    }
}
