using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// In-game pause / settings menu. A MENU button opens an overlay with volume controls,
/// Resume, and Quit to Main Menu. Freezes the match while open (turn-based, safe to pause).
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    public GameObject panel;
    public GameObject openButton;       // the MENU button (hidden while paused)
    public TMP_Text   musicValueLabel;
    public TMP_Text   sfxValueLabel;
    public UnityEngine.UI.Image[] musicBars;   // 10 volume bars (filled in by Tools > Game Screen - 2 Pause Menu)
    public UnityEngine.UI.Image[] sfxBars;
    public Color barOnColor  = new Color(0.95f, 0.76f, 0.2f);
    public Color barOffColor = new Color(0.17f, 0.19f, 0.25f);
    public string     menuSceneName = "MainMenu";

    const float Step = 0.1f;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();   // cover the HUD / power-up bar
        }
        RefreshLabels();
        if (openButton != null) openButton.SetActive(false);
        Time.timeScale = 0f;                       // pause the match
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        if (panel != null) panel.SetActive(false);
        if (openButton != null) openButton.SetActive(true);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;                        // ALWAYS restore before leaving the scene
        SceneManager.LoadScene(menuSceneName);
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
}
