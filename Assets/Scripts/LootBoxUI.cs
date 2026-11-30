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
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
    }

    void Refresh()
    {
        if (costLabel   != null) costLabel.text   = "Cost: " + LootBoxManager.Cost + " " + Economy.TokenName;
        if (balanceLabel!= null) balanceLabel.text = "Your balance: " + Economy.Coins + " " + Economy.TokenName;
        if (resultLabel != null) resultLabel.text  = "Press OPEN to try your luck!";
        if (colorSwatch != null) colorSwatch.gameObject.SetActive(false);
        RefreshButton();
    }

    void RefreshButton()
    {
        if (openButton != null)
            openButton.interactable = LootBoxManager.CanOpen();
    }

    public void OnOpenPressed()
    {
        var result = LootBoxManager.Open();

        if (balanceLabel != null)
            balanceLabel.text = "Your balance: " + Economy.Coins + " " + Economy.TokenName;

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
                colorSwatch.color = prize.previewColor;
                colorSwatch.gameObject.SetActive(true);
            }
        }

        RefreshButton();
    }
}
