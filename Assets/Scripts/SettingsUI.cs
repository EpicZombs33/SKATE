using UnityEngine;
using TMPro;

/// <summary>
/// Settings panel: music + SFX volume (−/+ steps) and a Reset Progress button
/// (asks for confirmation in a dialog — it destroys paid-for tokens).
/// Volumes persist via SoundManager's static API.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    public GameObject panel;
    public GameObject openButton;
    public TMP_Text   musicValueLabel;
    public TMP_Text   sfxValueLabel;
    public TMP_Text   resetLabel;
    public TMP_Text   replayLabel;   // REPLAY TUTORIAL button text (Tools > Settings - Replay Tutorial Button)

    [Tooltip("Your public privacy policy link (the Google Doc 'Publish to the web' link). The PRIVACY button opens it.")]
    public string privacyUrl = "";

    [Header("Pixel Style (optional — set by Tools > Restyle Settings)")]
    public UnityEngine.UI.Image[] musicBars;   // 10 volume bars
    public UnityEngine.UI.Image[] sfxBars;     // 10 volume bars
    public Color barOnColor  = new Color(0.95f, 0.76f, 0.20f);
    public Color barOffColor = new Color(0.17f, 0.19f, 0.25f);

    const float Step = 0.1f;
    bool resetArmed;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        if (panel != null) panel.SetActive(true);
        resetArmed = false;
        RefreshLabels();
        UpdateResetLabel();
        if (openButton != null) openButton.SetActive(false);
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);
    }

    // ── Volume ────────────────────────────────────────────────────
    public void MusicUp()   { SoundManager.SetMusicVolume(SoundManager.GetMusicVolume() + Step); RefreshLabels(); }
    public void MusicDown() { SoundManager.SetMusicVolume(SoundManager.GetMusicVolume() - Step); RefreshLabels(); }
    public void SfxUp()     { SoundManager.SetSfxVolume(SoundManager.GetSfxVolume() + Step); RefreshLabels(); }
    public void SfxDown()   { SoundManager.SetSfxVolume(SoundManager.GetSfxVolume() - Step); RefreshLabels(); }

    void RefreshLabels()
    {
        if (musicValueLabel != null) musicValueLabel.text = Pct(SoundManager.GetMusicVolume());
        if (sfxValueLabel   != null) sfxValueLabel.text   = Pct(SoundManager.GetSfxVolume());
        FillBars(musicBars, SoundManager.GetMusicVolume());
        FillBars(sfxBars,   SoundManager.GetSfxVolume());
    }

    void FillBars(UnityEngine.UI.Image[] bars, float v)
    {
        if (bars == null) return;
        int lit = Mathf.RoundToInt(Mathf.Clamp01(v) * bars.Length);
        for (int i = 0; i < bars.Length; i++)
            if (bars[i] != null) bars[i].color = i < lit ? barOnColor : barOffColor;
    }

    string Pct(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";

    // ── Replay the first-game tutorial (and the one-time tips) next game ──
    public void OnReplayTutorialClicked()
    {
        TutorialManager.ResetTutorial();
        if (replayLabel != null)
        {
            replayLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            replayLabel.text = "TUTORIAL ON";
        }
    }

    // ── Open the privacy policy in the phone's browser (Google requires a link inside the app) ──
    public void OnPrivacyClicked()
    {
        if (string.IsNullOrEmpty(privacyUrl)) { Debug.LogWarning("Settings: Privacy Url is empty — paste it on SettingsUI in the Inspector."); return; }
        Application.OpenURL(privacyUrl);
    }

    // ── Reset progress ────────────────────────────────────────────
    // This wipes Skate Tokens, and tokens can be bought with real money. A two-tap button was
    // far too easy to hit by accident for something that destroys what someone paid for, so it
    // asks properly and says what it takes.
    public void OnResetClicked()
    {
        if (confirmRoot != null) return;        // already asking
        BuildConfirm();
    }

    void DoReset()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Economy.OnCoinsChanged?.Invoke(Economy.Coins);     // refresh any coin labels
        ShopInventory.OnChanged?.Invoke();
        resetArmed = false;
        UpdateResetLabel();
        RefreshLabels();
        Debug.Log("Progress reset — tokens, unlocks, achievements, and settings cleared.");
    }

    // ── "are you sure" dialog, built in code so it needs no scene setup ──
    GameObject confirmRoot;

    void CloseConfirm()
    {
        if (confirmRoot != null) Destroy(confirmRoot);
        confirmRoot = null;
    }

    void BuildConfirm()
    {
        // This script lives on SettingsController at the scene root, NOT under the Canvas, so
        // GetComponentInParent<Canvas>() finds nothing. Take the canvas from the panel instead.
        Canvas canvas = null;
        if (panel != null)      canvas = panel.GetComponentInParent<Canvas>();
        if (canvas == null && resetLabel != null) canvas = resetLabel.GetComponentInParent<Canvas>();
        if (canvas == null)     canvas = FindFirstObjectByType<Canvas>();

        // If there is still no canvas, DO NOTHING. Deleting someone's tokens because the
        // confirmation box could not be drawn is never the right answer.
        if (canvas == null)
        {
            Debug.LogWarning("Settings: no Canvas found, so the delete confirmation can't be shown. Nothing was deleted.");
            confirmRoot = null;
            return;
        }
        RectTransform parent = canvas.rootCanvas.GetComponent<RectTransform>();

        confirmRoot = new GameObject("DeleteDataConfirm", typeof(RectTransform));
        var rootRt = (RectTransform)confirmRoot.transform;
        rootRt.SetParent(parent, false);
        rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;
        confirmRoot.transform.SetAsLastSibling();

        // dim behind, tapping it cancels
        var dim = NewRect("Dim", rootRt);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        var dimImg = dim.gameObject.AddComponent<UnityEngine.UI.Image>();
        dimImg.color = new Color(0f, 0f, 0.02f, 0.75f);
        dim.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(CloseConfirm);

        // panel
        var panelRt = NewRect("Panel", rootRt);
        panelRt.anchorMin = panelRt.anchorMax = panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(1000f, 520f);
        var pimg = panelRt.gameObject.AddComponent<UnityEngine.UI.Image>();
        pimg.color = new Color(0.94f, 0.72f, 0.16f);        // gold frame

        var innerRt = NewRect("Inner", panelRt);
        innerRt.anchorMin = Vector2.zero; innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(8f, 8f); innerRt.offsetMax = new Vector2(-8f, -8f);
        innerRt.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.086f, 0.094f, 0.14f);

        MakeText(innerRt, "Title", "DELETE ALL DATA?", 54, new Color(0.96f, 0.84f, 0.35f),
                 new Vector2(0f, 170f), new Vector2(940f, 70f));
        MakeText(innerRt, "Body",
                 "This erases your Skate Tokens, every item you own,\nand all your achievements.\n\n" +
                 "Tokens you paid real money for are erased too,\nand they cannot be given back.",
                 34, new Color(0.84f, 0.86f, 0.92f),
                 new Vector2(0f, 20f), new Vector2(940f, 220f));

        MakeButton(innerRt, "CancelBtn", "KEEP MY STUFF", new Vector2(-230f, -165f),
                   new Color(0.23f, 0.24f, 0.31f), CloseConfirm);
        MakeButton(innerRt, "DeleteBtn", "DELETE", new Vector2(230f, -165f),
                   new Color(0.62f, 0.15f, 0.15f), () => { CloseConfirm(); DoReset(); });
    }

    RectTransform NewRect(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    TMP_Text MakeText(RectTransform parent, string name, string body, float size, Color col,
                      Vector2 pos, Vector2 sizeDelta)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = body; t.fontSize = size; t.color = col;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (resetLabel != null) { t.font = resetLabel.font; t.fontMaterial = resetLabel.fontMaterial; }
        return t;
    }

    void MakeButton(RectTransform parent, string name, string label, Vector2 pos, Color fill,
                    UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(400f, 110f);
        rt.gameObject.AddComponent<UnityEngine.UI.Image>().color = fill;
        rt.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(onClick);
        MakeText(rt, "Label", label, 34, Color.white, Vector2.zero, new Vector2(380f, 90f));
    }

    void UpdateResetLabel()
    {
        if (resetLabel != null)
        {
            resetLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;   // keep it on one line
            resetLabel.text = resetArmed ? "SURE?" : "DELETE DATA";
        }
    }
}
