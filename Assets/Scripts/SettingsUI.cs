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
        ShowVersion();
        EnsureVibrationButton();
        UpdateTutorialLabel();
        if (openButton != null) openButton.SetActive(false);
    }

    GameObject versionLabel;

    /// <summary>
    /// Small dim build number along the bottom of the panel, e.g. "v0.2.0 (8)".
    /// Application.version alone is the same string for every upload, so during the beta
    /// this is the only way a tester can tell you which build they're actually running.
    /// Built in code, so there's nothing to wire up in either scene.
    /// </summary>
    void ShowVersion()
    {
        if (versionLabel != null || panel == null) return;

        RectTransform parent = panel.GetComponent<RectTransform>();
        if (parent == null) return;

        TMP_Text sample = panel.GetComponentInChildren<TMP_Text>(true);

        versionLabel = new GameObject("VersionLabel", typeof(RectTransform));
        var rt = (RectTransform)versionLabel.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 14f);
        rt.sizeDelta = new Vector2(700f, 40f);

        var t = versionLabel.AddComponent<TextMeshProUGUI>();
        t.text              = "v" + BuildInfo.Full;
        t.fontSize          = 26;
        t.color             = new Color(0.52f, 0.55f, 0.63f);
        t.alignment         = TextAlignmentOptions.Center;
        t.textWrappingMode  = TextWrappingModes.NoWrap;
        t.raycastTarget     = false;
        if (sample != null) { t.font = sample.font; t.fontMaterial = sample.fontMaterial; }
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

    // ── Vibration on/off ──────────────────────────────────────────
    // A copy of the REPLAY TUTORIAL button, added to the bottom row (Credits / Replay /
    // Delete Data) which is narrowed to fit four. Built in code — nothing to wire up.
    TMP_Text vibrationLabel;

    void EnsureVibrationButton()
    {
        if (vibrationLabel != null || panel == null) return;
        Transform replay = FindDeep(panel.transform, "ReplayTutorialButton");
        if (replay == null) return;
        Transform row = replay.parent;
        Transform credits = row.Find("CreditsButton");
        Transform reset   = row.Find("ResetButton");
        Transform policy  = row.Find("PrivacyButton");          // the scene's privacy POLICY link (bottom row)
        Transform close   = row.Find("SettingsCloseButton");

        GameObject vib = Instantiate(replay.gameObject, row);
        vib.name = "VibrationButton";
        var b = vib.GetComponent<UnityEngine.UI.Button>();
        if (b != null)
        {
            b.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            b.onClick.AddListener(() =>
            {
                JuiceFX.VibrationOn = !JuiceFX.VibrationOn;
                if (JuiceFX.VibrationOn) Lofelt.NiceVibrations.HapticPatterns.PlayPreset(Lofelt.NiceVibrations.HapticPatterns.PresetType.MediumImpact);
                UpdateVibrationLabel();
            });
        }
        vibrationLabel = vib.GetComponentInChildren<TMP_Text>(true);

        // PRIVACY (only for players Google says must be able to change ad consent: EEA/UK)
        Transform privacy = null;
        if (AdsManager.PrivacyOptionsRequired)
        {
            GameObject pv = Instantiate(replay.gameObject, row);
            pv.name = "AdChoicesButton";
            var pb = pv.GetComponent<UnityEngine.UI.Button>();
            if (pb != null)
            {
                pb.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                pb.onClick.AddListener(AdsManager.ShowPrivacyOptions);
            }
            var pl = pv.GetComponentInChildren<TMP_Text>(true);
            if (pl != null) { pl.textWrappingMode = TMPro.TextWrappingModes.NoWrap; pl.text = "AD CHOICES"; }
            privacy = pv.transform;
        }

        // Two tidy rows (was five squeezed across + a second "PRIVACY" down by Close):
        //   top:    CREDITS  TUTORIAL  VIBRATE
        //   bottom: DELETE DATA  PRIVACY POLICY  (AD CHOICES)  CLOSE
        var topRow = new[] { credits, replay, vib.transform };
        var botList = new System.Collections.Generic.List<Transform> { reset, policy };
        if (privacy != null) botList.Add(privacy);
        botList.Add(close);
        PlaceRow(topRow, 0.5f, -150f, 420f, 380f);
        PlaceRow(botList.ToArray(), 0f, 32f, privacy != null ? 380f : 420f, privacy != null ? 350f : 380f);

        // each button its own color so they stand out from the asphalt
        Tint(credits,       new Color(0.25f, 0.50f, 0.95f));
        Tint(replay,        new Color(0.22f, 0.70f, 0.35f));
        Tint(vib.transform, new Color(0.95f, 0.55f, 0.15f));
        Tint(policy,        new Color(0.12f, 0.62f, 0.66f));
        Tint(privacy,       new Color(0.58f, 0.36f, 0.85f));
        if (policy != null)
        {
            var t = policy.GetComponentInChildren<TMP_Text>(true);
            if (t != null) { t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.text = "PRIVACY POLICY"; t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = Mathf.Max(t.fontSize, 14f); }
        }
        UpdateVibrationLabel();
    }

    void UpdateVibrationLabel()
    {
        if (vibrationLabel == null) return;
        vibrationLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        vibrationLabel.text = JuiceFX.VibrationOn ? "VIBRATE: ON" : "VIBRATE: OFF";
    }

    // lays buttons out in a centered row; anchorY 0.5 = middle of the panel, 0 = bottom edge
    static void PlaceRow(Transform[] items, float anchorY, float y, float stepX, float width)
    {
        int n = 0; foreach (var t in items) if (t != null) n++;
        int i = 0;
        foreach (var t in items)
        {
            var rt = t as RectTransform;
            if (rt == null) continue;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.pivot = new Vector2(0.5f, anchorY == 0f ? 0f : 0.5f);   // bottom row sits ON the bottom edge
            rt.anchoredPosition = new Vector2(-(n - 1) * stepX / 2f + i * stepX, y);
            rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
            i++;
        }
    }

    static void Tint(Transform t, Color c)
    {
        if (t == null) return;
        var img = t.GetComponent<UnityEngine.UI.Image>();
        if (img != null) img.color = c;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }

    string Pct(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";

    // ── Tutorial on/off: ON replays the first-game tutorial (and the one-time tips) next game,
    //    OFF skips them. The button flips between the two. ──
    public void OnReplayTutorialClicked()
    {
        if (TutorialManager.IsOn) TutorialManager.TurnOff();
        else                      TutorialManager.ResetTutorial();
        UpdateTutorialLabel();
    }

    void UpdateTutorialLabel()
    {
        if (replayLabel == null) return;
        replayLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        replayLabel.text = TutorialManager.IsOn ? "TUTORIAL: ON" : "TUTORIAL: OFF";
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
