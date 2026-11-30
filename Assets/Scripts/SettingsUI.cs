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
    }

    string Pct(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";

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
            resetLabel.text = resetArmed ? "TAP AGAIN TO CONFIRM" : "RESET PROGRESS";
    }
}
