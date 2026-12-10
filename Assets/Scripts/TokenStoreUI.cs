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

    [Header("Pixel Style (optional — set by Tools > Restyle Token Store)")]
    public Sprite   adIcon;                 // TV icon for the Watch Ad card
    public Sprite[] packIcons;              // coin piles, one per pack (same order as TokenStore.Packs)
    public Color[]  ribbonColors;           // ribbon color per pack (same order)
    public Color    adRibbonColor = new Color(0.95f, 0.45f, 0.10f);

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()  { Economy.OnCoinsChanged += OnCoins; IAPManager.OnStoreUpdated += OnStoreUpdated; }
    void OnDisable() { Economy.OnCoinsChanged -= OnCoins; IAPManager.OnStoreUpdated -= OnStoreUpdated; }

    // The "watch an ad" row only used to refresh on a coin change or re-opening the panel,
    // so the WAIT cooldown never flipped back to FREE on its own while the store sat open —
    // it looked permanently stuck. Poll the ad's own readiness once a second and only
    // rebuild the rows when it actually changes (no needless flicker while idle).
    float adCheckTimer;
    void Update()
    {
        if (panel == null || !panel.activeSelf) return;
        adCheckTimer -= Time.unscaledDeltaTime;
        if (adCheckTimer > 0f) return;
        adCheckTimer = 1f;

        // Always refresh once a second while the store is open -- not just when readiness
        // flips -- so the WAIT countdown actually counts down instead of sitting frozen.
        Build();
    }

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
        int idx = System.Array.IndexOf(TokenStore.Packs, p);
        StyleCard(row, p.tokens,
                  packIcons != null && idx >= 0 && idx < packIcons.Length ? packIcons[idx] : null,
                  p.bonusLabel,
                  ribbonColors != null && idx >= 0 && idx < ribbonColors.Length ? ribbonColors[idx] : adRibbonColor);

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
        int amount = AdsManager.TokensPerAd;
        SetText(row, "Amount", amount + " " + Economy.TokenName);
        SetText(row, "Bonus", "WATCH AD");
        StyleCard(row, amount, adIcon, "WATCH AD", adRibbonColor);

        bool ready = AdsManager.Instance != null && AdsManager.Instance.IsReady();

        // Tell "the ad hasn't loaded yet" apart from "you're on cooldown" apart from
        // ready-to-watch -- a bare "WAIT" forever looked identical to actually stuck.
        string label;
        if (AdsManager.AdsLeftToday() <= 0) label = "DONE TODAY";
        else if (ready) label = "FREE (" + AdsManager.AdsLeftToday() + " left)";
        else if (AdsManager.Instance == null || !AdsManager.Instance.HasLoadedAd()) label = "LOADING";
        else
        {
            float s = AdsManager.Instance.CooldownSecondsLeft();
            label = s > 60f ? Mathf.CeilToInt(s / 60f) + "m" : Mathf.CeilToInt(s) + "s";
        }

        Transform btnT = row.transform.Find("BuyButton");
        Button   btn = btnT != null ? btnT.GetComponent<Button>() : null;
        TMP_Text lbl = btnT != null ? btnT.GetComponentInChildren<TMP_Text>() : null;
        if (lbl != null) lbl.text = label;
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

    // Card look: icon, "600 / tokens" amount, and a colored ribbon (hidden when there's no tag).
    // Does nothing unless the pixel style has been set up.
    void StyleCard(GameObject row, int tokens, Sprite icon, string tag, Color ribbon)
    {
        if (adIcon == null) return;

        Transform iconT = row.transform.Find("Icon");
        if (iconT != null)
        {
            Image img = iconT.GetComponent<Image>();
            if (img != null) { img.sprite = icon; img.enabled = icon != null; }
        }

        SetText(row, "Amount", tokens + "\n<size=55%><color=#BEC3D2>tokens</color></size>");

        Transform rib = row.transform.Find("Ribbon");
        if (rib != null)
        {
            bool show = !string.IsNullOrEmpty(tag);
            rib.gameObject.SetActive(show);
            Image ri = rib.GetComponent<Image>();
            if (ri != null) ri.color = ribbon;
            Transform bonus = rib.Find("Bonus");
            if (bonus != null)
            {
                TMP_Text bt = bonus.GetComponent<TMP_Text>();
                if (bt != null) bt.text = tag;
            }
        }
    }

    void SetText(GameObject row, string childName, string value)
    {
        Transform t = row.transform.Find(childName);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = value;
    }
}
