using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runtime shop screen. Builds one row per ShopCatalog item with a BUY / EQUIP /
/// EQUIPPED button. Mirrors the (working) AchievementListUI approach: controller
/// lives on its own always-active object, panel toggled on open/close, rows cloned
/// from a kept template, layout force-rebuilt.
/// </summary>
public class ShopUI : MonoBehaviour
{
    // Guards every buy button (power-ups and regular items) against a fast double-tap
    // registering as two purchases before the row rebuilds with a fresh button.
    static float lastBuyClickTime = -999f;
    const float BuyClickCooldown = 0.4f;

    [Header("References")]
    public GameObject panel;
    public Transform  contentParent;   // ScrollView > Viewport > Content
    public GameObject entryPrefab;     // row template (kept, never destroyed)
    public TMP_Text   coinText;
    public GameObject openButton;      // the SHOP button (hidden while open)

    [Header("Colors")]
    public Color buyColor       = new Color(0.20f, 0.55f, 0.25f);
    public Color buyPoorColor   = new Color(0.30f, 0.30f, 0.30f);
    public Color equipColor     = new Color(0.20f, 0.35f, 0.65f);
    public Color equippedColor  = new Color(0.70f, 0.55f, 0.12f);

    [Header("Category Tabs (assigned by the builder)")]
    public Button[] tabs;
    public Color tabActiveColor = new Color(0.50f, 0.40f, 0.12f);
    public Color tabIdleColor   = new Color(0.18f, 0.18f, 0.18f);

    ShopCategory currentCategory = ShopCategory.CardBack;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()  { Economy.OnCoinsChanged += OnCoins; }
    void OnDisable() { Economy.OnCoinsChanged -= OnCoins; }
    void OnCoins(int c) { UpdateCoinText(); }

    public void Open()
    {
        if (panel != null) panel.SetActive(true);
        UpdateCoinText();
        ShowCategory((int)currentCategory);
        if (openButton != null) openButton.SetActive(false);
    }

    // Called by the tab buttons (one per ShopCategory, in enum order).
    public void ShowCategory(int index)
    {
        currentCategory = (ShopCategory)index;
        UpdateTabHighlight();
        Build();
        // start the item row at the first card
        ScrollRect sr = contentParent != null ? contentParent.GetComponentInParent<ScrollRect>() : null;
        if (sr != null) { Canvas.ForceUpdateCanvases(); sr.horizontalNormalizedPosition = 0f; }
    }

    void UpdateTabHighlight()
    {
        if (tabs == null) return;
        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] == null) continue;
            Image img = tabs[i].GetComponent<Image>();
            if (img != null) img.color = (i == (int)currentCategory) ? tabActiveColor : tabIdleColor;
        }
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);
    }

    void UpdateCoinText()
    {
        if (coinText != null) coinText.text = Economy.Coins + " " + Economy.TokenName;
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

        // cheapest first (free items lead); same price keeps the catalog order
        // LIMITED tab (ShopCategory.Bundle): every limited-time item, bundle first
        bool limitedTab = currentCategory == ShopCategory.Bundle;
        foreach (ShopItem item in System.Linq.Enumerable.OrderBy(ShopCatalog.All, it => it.category == ShopCategory.Bundle ? -1 : it.price))
        {
            if (limitedTab ? !ShopCatalog.IsLimited(item) : item.category != currentCategory) continue;   // only the active tab's items
            if (ShopCatalog.IsExclusive(item) && !ShopInventory.IsOwned(item)) continue;   // testers-only reward
            if (item.category == ShopCategory.Bundle && !ShopBundles.Visible(item)) continue;   // limited bundle is over
            if (ShopCatalog.IsSeasonOver(item) && !ShopInventory.IsOwned(item)) continue;        // Christmas decks after Jan 4
            GameObject row = Instantiate(entryPrefab, contentParent);
            row.SetActive(true);
            ConfigureRow(row, item);
            if (ShopCatalog.IsLimited(item) && item.category != ShopCategory.Bundle && !ShopCatalog.IsSeasonOver(item))
                SetText(row, "Category", ShopCatalog.CategoryName(item.category) + "  -  " + ShopCatalog.LeavesText());
        }

        if (contentParent is RectTransform crt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
    }

    void ConfigureRow(GameObject row, ShopItem item)
    {
        SetPreview(row, item);
        SetText(row, "Name", item.displayName);

        Transform btnT = row.transform.Find("ActionButton");
        Button btn = btnT != null ? btnT.GetComponent<Button>() : null;
        Image  btnImg = btnT != null ? btnT.GetComponent<Image>() : null;
        TMP_Text btnLabel = btnT != null ? btnT.GetComponentInChildren<TMP_Text>() : null;
        if (btn == null) return;

        btn.onClick.RemoveAllListeners();

        // ── Bundles: one buy gives every piece; price drops for pieces you already own ──
        if (item.category == ShopCategory.Bundle)
        {
            int total = ShopBundles.PieceCount(item), missing = ShopBundles.Missing(item);
            string leaves = ShopBundles.Leaves(item);
            string sub = total + " items" + (missing < total && missing > 0 ? "  (you have " + (total - missing) + ")" : "");
            SetText(row, "Category", (leaves != null ? leaves + "  -  " : "") + sub);
            if (missing == 0)
            {
                if (btnLabel != null) btnLabel.text = "OWNED";
                if (btnImg != null)   btnImg.color = equippedColor;
                btn.interactable = false;
                return;
            }
            int price = ShopBundles.Price(item);
            bool afford = Economy.Coins >= price;
            if (btnLabel != null) btnLabel.text = "BUY  " + price;
            if (btnImg != null)   btnImg.color = afford ? buyColor : buyPoorColor;
            btn.interactable = afford;
            ShopItem b = item;
            btn.onClick.AddListener(() =>
            {
                if (Time.unscaledTime - lastBuyClickTime < BuyClickCooldown) return;
                lastBuyClickTime = Time.unscaledTime;
                if (ShopBundles.Buy(b))
                {
                    UpdateCoinText();
                    ShowPurchaseToast(b.displayName + " unlocked!\nEquip the pieces in their tabs.");
                    Build();
                }
            });
            return;
        }

        // ── Power-ups: a stash you top up (no equip) ──
        if (item.consumable)
        {
            SetText(row, "Category", ShopCatalog.CategoryName(item.category) + "   x" + ShopInventory.GetCount(item.id));
            bool canBuy = Economy.Coins >= item.price;
            if (btnLabel != null) btnLabel.text = "BUY  " + item.price;
            if (btnImg != null)   btnImg.color = canBuy ? buyColor : buyPoorColor;
            btn.interactable = canBuy;
            ShopItem c = item;
            btn.onClick.AddListener(() =>
            {
                // A fast double-tap can land two clicks before Build() rebuilds this
                // row with a fresh button, buying (and spending coins on) the item twice.
                if (Time.unscaledTime - lastBuyClickTime < BuyClickCooldown) return;
                lastBuyClickTime = Time.unscaledTime;
                if (ShopInventory.BuyConsumable(c))
                {
                    UpdateCoinText();
                    // Power-ups don't equip, so without this there's no confirmation at
                    // all beyond a small "x2" in the row -- easy to not notice and buy
                    // more than you meant to.
                    ShowPurchaseToast("Bought " + c.displayName + "!\nYou now have " + ShopInventory.GetCount(c.id) + ".");
                    Build();
                }
            });
            return;
        }

        SetText(row, "Category", ShopCatalog.CategoryName(item.category));

        bool owned    = ShopInventory.IsOwned(item);
        bool equipped = ShopInventory.IsEquipped(item);

        if (equipped)
        {
            if (btnLabel != null) btnLabel.text = "EQUIPPED";
            if (btnImg != null)   btnImg.color = equippedColor;
            btn.interactable = false;
        }
        else if (owned)
        {
            if (btnLabel != null) btnLabel.text = "EQUIP";
            if (btnImg != null)   btnImg.color = equipColor;
            btn.interactable = true;
            ShopItem captured = item;
            btn.onClick.AddListener(() => { ShopInventory.Equip(captured); Build(); });
        }
        else
        {
            bool canAfford = Economy.Coins >= item.price;
            if (btnLabel != null) btnLabel.text = "BUY  " + item.price;
            if (btnImg != null)   btnImg.color = canAfford ? buyColor : buyPoorColor;
            btn.interactable = canAfford;
            ShopItem captured = item;
            btn.onClick.AddListener(() =>
            {
                if (Time.unscaledTime - lastBuyClickTime < BuyClickCooldown) return;
                lastBuyClickTime = Time.unscaledTime;
                if (ShopInventory.Buy(captured))
                {
                    ShopInventory.Equip(captured);   // auto-equip what you just bought
                    UpdateCoinText();
                    Build();
                }
            });
        }
    }

    // ── purchase confirmation toast (power-ups) ──
    GameObject toastObj;
    TMP_Text   toastText;
    Coroutine  toastRoutine;

    void EnsureToast()
    {
        if (toastObj != null) return;
        toastObj = new GameObject("PurchaseToast", typeof(RectTransform), typeof(Image));
        toastObj.transform.SetParent(panel.transform, false);
        var img = toastObj.GetComponent<Image>();
        img.color = new Color(0.05f, 0.05f, 0.08f, 0.97f);
        var rt = (RectTransform)toastObj.transform;
        // Proportional to the panel instead of a fixed pixel width -- a fixed 620px box
        // could run past the edges of the screen on a narrower phone. This always stays
        // within the panel no matter how wide the panel itself ends up being.
        rt.anchorMin = new Vector2(0.08f, 0.40f);
        rt.anchorMax = new Vector2(0.92f, 0.60f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        var txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(toastObj.transform, false);
        var txtRt = (RectTransform)txtGO.transform;
        txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(24, 12); txtRt.offsetMax = new Vector2(-24, -12);
        toastText = txtGO.AddComponent<TextMeshProUGUI>();
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.enableAutoSizing = true;
        toastText.fontSizeMin = 24;
        toastText.fontSizeMax = 38;
        toastText.color = Color.white;
        toastText.fontStyle = FontStyles.Bold;
        toastText.outlineWidth = 0.2f;
        toastText.outlineColor = new Color32(0, 0, 0, 255);

        toastObj.SetActive(false);
    }

    void ShowPurchaseToast(string message)
    {
        EnsureToast();
        toastText.text = message;
        toastObj.transform.SetAsLastSibling();
        toastObj.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastAfterDelay());
    }

    IEnumerator HideToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        if (toastObj != null) toastObj.SetActive(false);
    }

    // ── small helpers ──
    void SetText(GameObject row, string childName, string value)
    {
        Transform t = row.transform.Find(childName);
        if (t == null) return;
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = value;
    }

    void SetSwatch(GameObject row, string childName, Color color)
    {
        Transform t = row.transform.Find(childName);
        if (t == null) return;
        Image img = t.GetComponent<Image>();
        if (img != null) img.color = color;
    }

    // Shows the item's real art (Resources/ShopPreviews/<item id>) if it exists,
    // otherwise falls back to the plain color block.
    void SetPreview(GameObject row, ShopItem item)
    {
        Transform t = row.transform.Find("Swatch");
        if (t == null) return;
        Image img = t.GetComponent<Image>();
        if (img == null) return;
        // Skater tab: your own pixel skater wearing that shirt color
        Sprite art = item.category == ShopCategory.Skater || item.category == ShopCategory.Hat ? PixelSkaterAnims.Preview(PlayerProfile.Skater, item) : null;
        if (art == null) art = Resources.Load<Sprite>("ShopPreviews/" + item.id);
        if (art != null)
        {
            img.sprite = art;
            img.color = Color.white;
            img.preserveAspect = true;
        }
        else
        {
            img.sprite = null;
            img.color = item.previewColor;
            img.preserveAspect = false;
        }
    }
}
