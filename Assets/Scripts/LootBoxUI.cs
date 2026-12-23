using System.Collections.Generic;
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

    // Built in code the first time it's needed — asks before equipping a new prize
    // instead of doing it automatically.
    GameObject equipButtonObj;
    TMP_Text   equipButtonLabel;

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
        StyleOpenAsSkateboard();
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
        HideEquip();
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
        int free = LootBoxManager.FreeBoxes;
        string freeLine = free > 0 ? "You have " + free + " FREE box" + (free > 1 ? "es" : "") + "!\n" : "";
        costLabel.text = Pixel
            ? freeLine + "Win a random item you don't own!\n<size=80%><color=#BEC3D2>" + odds + "</color></size>"
            : (free > 0 ? freeLine : "Cost: " + LootBoxManager.Cost + " " + Economy.TokenName + "\n") + odds;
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

    // ── Opening animation (Resources/LootBox) ─────────────────────
    // The chest shakes, light leaks out, the lid bursts open, then the prize shows with a
    // burst in its rarity color (gray / blue / purple / gold, by price).
    bool animating;
    Sprite chestIdle;
    static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

    static Sprite[] Sheet(string path, int frame)
    {
        if (sheets.TryGetValue(path, out Sprite[] s)) return s;
        Texture2D t = Resources.Load<Texture2D>(path);
        if (t != null)
        {
            t.filterMode = FilterMode.Point;
            int n = t.width / frame;
            s = new Sprite[n];
            for (int i = 0; i < n; i++)
                s[i] = Sprite.Create(t, new Rect(i * frame, 0, frame, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        sheets[path] = s;
        return s;
    }

    static string Rarity(ShopItem it)
    {
        if (it == null || it.price <= 350) return "common";
        if (it.price <= 650) return "rare";
        if (it.price <= 950) return "epic";
        return "legendary";
    }

    public void OnOpenPressed()
    {
        if (animating) return;
        var result = LootBoxManager.Open();
        Sprite[] chest = Pixel ? Sheet("LootBox/lootbox_open", 64) : null;
        if (chest != null && chest.Length > 4 && !result.consolation && result.prize != null)
        {
            StartCoroutine(OpenAnim(result, chest));
            return;
        }
        ShowResult(result);
    }

    System.Collections.IEnumerator OpenAnim(LootBoxManager.OpenResult result, Sprite[] chest)
    {
        animating = true;
        if (openButton != null) openButton.interactable = false;
        HideEquip();
        if (colorSwatch != null) colorSwatch.gameObject.SetActive(false);
        if (resultLabel != null) resultLabel.gameObject.SetActive(false);
        if (costLabel != null) costLabel.gameObject.SetActive(false);
        chestImage.gameObject.SetActive(true);
        if (chestIdle == null) chestIdle = chestImage.sprite;
        bool keepAspect = chestImage.preserveAspect;
        chestImage.preserveAspect = true;
        for (int i = 4; i < chest.Length; i++)          // frames 0-3 are the idle bob
        {
            chestImage.sprite = chest[i];
            yield return new WaitForSecondsRealtime(i < 10 ? 0.07f : 0.09f);
        }
        chestImage.sprite = chestIdle;
        chestImage.preserveAspect = keepAspect;
        animating = false;
        ShowResult(result);
        StartCoroutine(RevealBurst(result.prize));
    }

    Image burstImg;
    System.Collections.IEnumerator RevealBurst(ShopItem prize)
    {
        Sprite[] f = Sheet("LootBox/reveal_" + Rarity(prize), 64);
        if (f == null || colorSwatch == null) yield break;
        if (burstImg == null)
        {
            var go = new GameObject("RevealBurst", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(colorSwatch.transform.parent, false);
            burstImg = go.GetComponent<Image>();
            burstImg.raycastTarget = false;
            burstImg.preserveAspect = true;
        }
        var srt = colorSwatch.rectTransform; var brt = burstImg.rectTransform;
        brt.anchorMin = srt.anchorMin; brt.anchorMax = srt.anchorMax; brt.pivot = srt.pivot;
        brt.anchoredPosition = srt.anchoredPosition;
        float side = Mathf.Max(srt.rect.width, srt.rect.height) * 1.8f;
        brt.sizeDelta = new Vector2(side, side);
        burstImg.transform.SetSiblingIndex(colorSwatch.transform.GetSiblingIndex());   // just behind the prize
        burstImg.gameObject.SetActive(true);
        for (int i = 0; i < f.Length; i++) { burstImg.sprite = f[i]; yield return new WaitForSecondsRealtime(0.08f); }
        burstImg.gameObject.SetActive(false);
    }

    void ShowResult(LootBoxManager.OpenResult result)
    {
        UpdateCostLabel();   // odds change after every box

        if (balanceLabel != null)
            balanceLabel.text = Pixel ? Economy.Coins.ToString() : "Your balance: " + Economy.Coins + " " + Economy.TokenName;

        HideEquip();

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
                // the gold sparkle (ChestGlow) used to draw on top of the prize — put the prize in front
                Transform glow = colorSwatch.transform.parent != null ? colorSwatch.transform.parent.Find("ChestGlow") : null;
                if (glow != null && glow.GetSiblingIndex() > colorSwatch.transform.GetSiblingIndex())
                    colorSwatch.transform.SetSiblingIndex(glow.GetSiblingIndex());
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

        if (!result.consolation)
            ShowEquipButton(result.prize);

        RefreshButton();
    }

    // ── Skateboard buttons ───────────────────────────────────────
    // OPEN and EQUIP use the same deck + wheels art as the CLOSE button (like every other
    // menu button). While EQUIP is showing, the two sit side by side, centred as a pair.

    bool openStyled;
    Vector2 openHome;
    const float PairGap = 32f;

    RectTransform CloseTemplate()
    {
        if (panel == null) return null;
        Transform t = panel.transform.Find("Safe/CloseBtn");
        return t as RectTransform;
    }

    void StyleOpenAsSkateboard()
    {
        if (openStyled || openButton == null) return;
        RectTransform close = CloseTemplate();
        if (close == null) return;
        openStyled = true;

        RectTransform ort = (RectTransform)openButton.transform;
        openHome = ort.anchoredPosition;

        Image openImg = openButton.GetComponent<Image>();
        Image closeImg = close.GetComponent<Image>();
        if (openImg != null && closeImg != null)
        {
            openImg.sprite = closeImg.sprite;
            openImg.type = closeImg.type;
            openImg.pixelsPerUnitMultiplier = closeImg.pixelsPerUnitMultiplier;
            openImg.preserveAspect = closeImg.preserveAspect;
        }
        ort.sizeDelta = new Vector2(close.rect.width, close.rect.height);   // same size as CLOSE / EQUIP

        Transform wheels = close.Find("Wheels");
        if (wheels != null)
        {
            Transform w = Instantiate(wheels.gameObject, ort).transform;
            w.name = "Wheels";
            w.SetAsFirstSibling();
        }

        // "OPEN" on the left half of the deck, coin + price on the right half
        // (the deck is the 36%–80% band of the button, above the wheels)
        const float deckY = 12f;
        var txt = ort.Find("Text") as RectTransform;
        if (txt != null)
        {
            txt.anchorMin = new Vector2(0.06f, 0.36f); txt.anchorMax = new Vector2(0.5f, 0.8f);
            txt.offsetMin = txt.offsetMax = Vector2.zero;
            var t = txt.GetComponent<TMP_Text>();
            if (t != null) { t.alignment = TextAlignmentOptions.Right; t.textWrappingMode = TextWrappingModes.NoWrap; }
        }
        var coin = ort.Find("CostCoin") as RectTransform;
        if (coin != null)
        {
            coin.anchorMin = coin.anchorMax = new Vector2(0.5f, 0.5f);
            coin.pivot = new Vector2(0f, 0.5f);
            coin.anchoredPosition = new Vector2(18f, deckY);
            coin.sizeDelta = new Vector2(44f, 44f);
        }
        var cost = ort.Find("Cost") as RectTransform;
        if (cost != null)
        {
            cost.anchorMin = cost.anchorMax = new Vector2(0.5f, 0.5f);
            cost.pivot = new Vector2(0f, 0.5f);
            cost.anchoredPosition = new Vector2(70f, deckY);
            cost.sizeDelta = new Vector2(150f, 56f);
            var t = cost.GetComponent<TMP_Text>();
            if (t != null) { t.alignment = TextAlignmentOptions.Left; t.textWrappingMode = TextWrappingModes.NoWrap; }
        }
    }

    // EQUIP: a copy of the CLOSE skateboard, green.
    void EnsureEquipButton()
    {
        if (equipButtonObj != null || openButton == null) return;
        RectTransform close = CloseTemplate();
        Transform parent = openButton.transform.parent;
        if (close == null || parent == null) return;

        equipButtonObj = Instantiate(close.gameObject, parent);
        equipButtonObj.name = "EquipButton";
        Button b = equipButtonObj.GetComponent<Button>();
        if (b != null) b.onClick = new Button.ButtonClickedEvent();   // drop the copied CLOSE action
        Image bg = equipButtonObj.GetComponent<Image>();
        if (bg != null) bg.color = new Color(0.20f, 0.62f, 0.30f, 1f);
        equipButtonLabel = equipButtonObj.GetComponentInChildren<TMP_Text>(true);

        RectTransform ort = (RectTransform)openButton.transform;
        RectTransform rt = (RectTransform)equipButtonObj.transform;
        rt.anchorMin = rt.anchorMax = ort.anchorMin;
        rt.pivot = new Vector2(0.5f, 0.5f);
        equipButtonObj.SetActive(false);
    }

    void ShowEquipButton(ShopItem prize)
    {
        if (prize == null) return;
        EnsureEquipButton();
        if (equipButtonObj == null) return;

        // centre OPEN + EQUIP as a pair
        RectTransform ort = (RectTransform)openButton.transform;
        RectTransform ert = (RectTransform)equipButtonObj.transform;
        float ow = ort.rect.width, ew = ert.rect.width;
        float total = ow + PairGap + ew;
        float left = openHome.x - total * 0.5f;
        ort.anchoredPosition = new Vector2(left + ow * 0.5f, openHome.y);
        ert.anchoredPosition = new Vector2(left + ow + PairGap + ew * 0.5f, openHome.y);

        equipButtonObj.SetActive(true);
        equipButtonObj.transform.SetAsLastSibling();
        if (equipButtonLabel != null) equipButtonLabel.text = "EQUIP";

        Button btn = equipButtonObj.GetComponent<Button>();
        btn.interactable = true;
        btn.onClick.RemoveAllListeners();
        ShopItem captured = prize;
        btn.onClick.AddListener(() =>
        {
            ShopInventory.Equip(captured);
            if (equipButtonLabel != null) equipButtonLabel.text = "EQUIPPED!";
            btn.interactable = false;
        });
    }

    // Hides EQUIP and puts OPEN back in the middle.
    void HideEquip()
    {
        if (equipButtonObj != null) equipButtonObj.SetActive(false);
        if (openStyled && openButton != null) ((RectTransform)openButton.transform).anchoredPosition = openHome;
    }
}
