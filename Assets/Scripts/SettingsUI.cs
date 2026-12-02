using UnityEngine;
using TMPro;

/// <summary>
/// Settings panel: music + SFX volume (−/+ steps) and a Reset Progress button
/// (two-tap confirm). Volumes persist via SoundManager's static API.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    public GameObject panel;
    public GameObject openButton;
    public TMP_Text   musicValueLabel;
    public TMP_Text   sfxValueLabel;
    public TMP_Text   resetLabel;
    public TMP_Text   replayLabel;   // REPLAY TUTORIAL button text (Tools > Settings - Replay Tutorial Button)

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

    // ── Reset progress (two-tap confirm) ──────────────────────────
    public void OnResetClicked()
    {
        if (!resetArmed)
        {
            resetArmed = true;
            UpdateResetLabel();
            return;
        }

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Economy.OnCoinsChanged?.Invoke(Economy.Coins);     // refresh any coin labels
        ShopInventory.OnChanged?.Invoke();
        resetArmed = false;
        UpdateResetLabel();
        RefreshLabels();
        Debug.Log("Progress reset — tokens, unlocks, achievements, and settings cleared.");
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
