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

        foreach (ShopItem item in ShopCatalog.All)
        {
            if (item.category != currentCategory) continue;   // only the active tab's items
            GameObject row = Instantiate(entryPrefab, contentParent);
            row.SetActive(true);
            ConfigureRow(row, item);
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
                if (ShopInventory.BuyConsumable(c)) { UpdateCoinText(); Build(); }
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
                if (ShopInventory.Buy(captured))
                {
                    ShopInventory.Equip(captured);   // auto-equip what you just bought
                    UpdateCoinText();
                    Build();
                }
            });
        }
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
        Sprite art = Resources.Load<Sprite>("ShopPreviews/" + item.id);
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
