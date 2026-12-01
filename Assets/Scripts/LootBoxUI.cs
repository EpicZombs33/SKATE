using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Loot Box panel UI. Built by Tools > Add Loot Box Panel.
/// Shows cost, lets player open, animates the result.
/// </summary>
public class LootBoxUI : MonoBehaviour
{
    public static LootBoxUI Instance;

    [Header("Panel")]
    public GameObject panel;

    [Header("Labels")]
    public TMP_Text costLabel;
    public TMP_Text resultLabel;
    public TMP_Text balanceLabel;

    [Header("Result swatch")]
    public Image colorSwatch;

    [Header("Buttons")]
    public Button openButton;

    [Header("Pixel Style (optional — set by Tools > Restyle Loot Box)")]
    public Image chestImage;     // the closed chest, shown before opening
    bool Pixel => chestImage != null;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()  { Economy.OnCoinsChanged += OnCoinsChanged; }
    void OnDisable() { Economy.OnCoinsChanged -= OnCoinsChanged; }

    void OnCoinsChanged(int _) => RefreshButton();

    public void Open()
    {
        if (panel != null)
        {
            ShowBackdrop();
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (_backdrop != null) _backdrop.SetActive(false);
    }

    // Full-screen cover behind the panel so the main menu doesn't peek out around it.
    GameObject _backdrop;

    void ShowBackdrop()
    {
        Image frameImg = panel.GetComponent<Image>();
        if (frameImg != null && frameImg.sprite != null) return;   // the framed panel already covers the screen
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        RectTransform canvasRT = canvas.rootCanvas.GetComponent<RectTransform>();

        if (_backdrop == null)
        {
            // Lives INSIDE the panel as its first child: drawn behind the panel's text and
            // buttons, and hidden automatically whenever the panel is hidden.
            _backdrop = new GameObject("LootBoxBackdrop", typeof(RectTransform), typeof(Image));
            _backdrop.transform.SetParent(panel.transform, false);

            Image panelImg = panel.GetComponent<Image>();
            Color c = panelImg != null ? panelImg.color : new Color(0.05f, 0.05f, 0.05f, 1f);
            c.a = 1f;
            _backdrop.GetComponent<Image>().color = c;   // also blocks clicks on the menu behind it
        }

        // Size it to cover the whole screen, whatever size the panel is.
        RectTransform rt = _backdrop.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = canvasRT.rect.size * 1.5f;
        rt.position = canvasRT.position;
        _backdrop.transform.SetAsFirstSibling();
        _backdrop.SetActive(true);
    }

    void Refresh()
    {
        UpdateCostLabel();
        if (balanceLabel!= null) balanceLabel.text = Pixel ? Economy.Coins.ToString() : "Your balance: " + Economy.Coins + " " + Economy.TokenName;
        if (resultLabel != null) resultLabel.text  = "Press OPEN to try your luck!";
        if (colorSwatch != null) colorSwatch.gameObject.SetActive(false);
        if (Pixel)
        {
            chestImage.gameObject.SetActive(true);
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            if (costLabel != null) costLabel.gameObject.SetActive(true);
        }
        RefreshButton();
    }

    // Cost line plus the odds, which Google Play requires before purchase.
    void UpdateCostLabel()
    {
        if (costLabel == null) return;
        int left = LootBoxManager.RemainingCount();
        string odds = left > 0
            ? "1 of " + left + " items you don't own · " + (100f / left).ToString("0.#") + "% chance each"
            : "You own every item. Opening gives 100 tokens.";
        costLabel.text = Pixel
            ? "Win a random item you don't own!\n<size=80%><color=#BEC3D2>" + odds + "</color></size>"
            : "Cost: " + LootBoxManager.Cost + " " + Economy.TokenName + "\n" + odds;
    }

    // The odds line on its own (shown under the prize too).
    string OddsText()
    {
        int left = LootBoxManager.RemainingCount();
        return left > 0
            ? "1 of " + left + " items you don't own · " + (100f / left).ToString("0.#") + "% chance each"
            : "You own every item. Opening gives 100 tokens.";
    }

    void RefreshButton()
    {
        if (openButton != null)
            openButton.interactable = LootBoxManager.CanOpen();
    }

    public void OnOpenPressed()
    {
        var result = LootBoxManager.Open();
        UpdateCostLabel();   // odds change after every box

        if (balanceLabel != null)
            balanceLabel.text = Pixel ? Economy.Coins.ToString() : "Your balance: " + Economy.Coins + " " + Economy.TokenName;

        if (result.consolation)
        {
            if (result.consolationAmt > 0)
            {
                if (resultLabel != null)
                    resultLabel.text = "You own everything!\nConsolation: +" + result.consolationAmt + " " + Economy.TokenName;
            }
            else
            {
                if (resultLabel != null)
                    resultLabel.text = "Not enough tokens!";
            }
            if (colorSwatch != null) colorSwatch.gameObject.SetActive(false);
        }
        else
        {
            ShopItem prize = result.prize;
            if (resultLabel != null)
                resultLabel.text = "YOU GOT:\n" + prize.displayName +
                                   "\n<size=70%>(" + ShopCatalog.CategoryName(prize.category) + ")</size>";
            if (colorSwatch != null)
            {
                Sprite art = Pixel ? Resources.Load<Sprite>("ShopPreviews/" + prize.id) : null;
                colorSwatch.sprite = art;
                colorSwatch.preserveAspect = art != null;
                colorSwatch.color = art != null ? Color.white : prize.previewColor;
                colorSwatch.gameObject.SetActive(true);
            }
            if (Pixel)
            {
                chestImage.gameObject.SetActive(false);
                if (resultLabel != null)
                    resultLabel.text = "YOU GOT: <color=#F2C232>" + prize.displayName + "</color> (" + ShopCatalog.CategoryName(prize.category) + ")" +
                                       "\n<size=80%><color=#BEC3D2>" + OddsText() + "</color></size>";
            }
        }

        if (Pixel && resultLabel != null)
        {
            if (result.consolation)
                resultLabel.text += "\n<size=80%><color=#BEC3D2>" + OddsText() + "</color></size>";
            resultLabel.gameObject.SetActive(true);
            if (costLabel != null) costLabel.gameObject.SetActive(false);
        }

        RefreshButton();
    }
}
