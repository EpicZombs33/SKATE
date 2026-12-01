using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// MenuManager — works across two separate scenes.
///
/// MAIN MENU SCENE SETUP:
///   1. Empty GameObject "MenuManager" + this script.
///   2. Wire mainMenuPanel (active by default), creditsPanel (inactive).
///   3. Leave gameOverPanel / resultText empty.
///   4. Button OnClick wiring:
///        Play         -> MenuManager.PlayGame
///        Achievements -> AchievementListUI.Open
///        Credits      -> MenuManager.OpenCredits
///        Back (credits) -> MenuManager.CloseCredits
///        Quit         -> MenuManager.QuitGame
///
/// GAME SCENE SETUP:
///   1. Empty GameObject "MenuManager" + this script.
///   2. Wire gameOverPanel (inactive by default) and resultText.
///   3. Leave mainMenuPanel / creditsPanel empty.
///   4. Button OnClick wiring:
///        Play Again   -> MenuManager.PlayAgain
///        Main Menu    -> MenuManager.BackToMenu
///
/// Scene names must match exactly (case-sensitive) what's in Build Settings.
/// </summary>
public class MenuManager : MonoBehaviour
{
    public static MenuManager Instance;

    [Header("Main Menu Scene Panels")]
    public GameObject mainMenuPanel;
    public GameObject creditsPanel;
    public GameObject difficultyPanel;   // shown when PLAY is pressed (main menu scene)

    [Header("Game Scene Panels")]
    public GameObject gameOverPanel;
    public TMP_Text resultText;

    [Header("Game over look (set by Tools > Game Screen - 8 Game Over + Pop-ups)")]
    public TMP_Text rewardText;                    // "1st place   +150" in the coin pill
    public UnityEngine.UI.Image winnerImage;       // gold medal if you win, else the winner's avatar
    public Sprite winSprite;
    public Sprite[] avatarSprites;                 // same order as AINames.Avatars

    [Header("Scene Names")]
    public string menuSceneName = "MainMenu";
    public string gameSceneName  = "Game";

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (gameOverPanel    != null) gameOverPanel.SetActive(false);
        if (creditsPanel     != null) creditsPanel.SetActive(false);
        if (difficultyPanel  != null) difficultyPanel.SetActive(false);
    }

    // ── Main menu ──────────────────────────────────────────────────
    public void PlayGame()
    {
        // If a difficulty chooser exists, show it first; otherwise just start.
        if (difficultyPanel != null) { OpenDifficulty(); return; }
        SceneManager.LoadScene(gameSceneName);
    }

    // ── Difficulty select ──────────────────────────────────────────
    public void OpenDifficulty()
    {
        if (difficultyPanel != null) difficultyPanel.SetActive(true);
        if (mainMenuPanel   != null) mainMenuPanel.SetActive(false);
    }

    public void CloseDifficulty()
    {
        if (difficultyPanel != null) difficultyPanel.SetActive(false);
        if (mainMenuPanel   != null) mainMenuPanel.SetActive(true);
    }

    [Header("Impossible Mode (optional)")]
    [Tooltip("Text shown when Impossible is tapped but not yet unlocked. Leave empty to skip.")]
    public TMPro.TMP_Text impossibleLockedText;

    public void PlayEasy()       { StartGame(Difficulty.Easy);   }
    public void PlayMedium()     { StartGame(Difficulty.Medium); }
    public void PlayHard()       { StartGame(Difficulty.Hard);   }
    public void PlayImpossible()
    {
        if (!AchievementManager.AllUnlocked())
        {
            if (impossibleLockedText != null)
            {
                impossibleLockedText.text = "Unlock ALL achievements to play Impossible!";
                CancelInvoke(nameof(ClearLockedText));
                Invoke(nameof(ClearLockedText), 3f);
            }
            Debug.Log("Impossible mode locked — unlock all achievements first.");
            return;
        }
        StartGame(Difficulty.Impossible);
    }

    void ClearLockedText() { if (impossibleLockedText != null) impossibleLockedText.text = ""; }

    void StartGame(Difficulty difficulty)
    {
        GameSettings.Difficulty = difficulty;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenCredits()  { if (creditsPanel != null) creditsPanel.SetActive(true);  }
    public void CloseCredits() { if (creditsPanel != null) creditsPanel.SetActive(false); }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit pressed (no effect in editor).");
    }

    // ── Game over (called by GameManager.CheckWinCondition) ────────
    public void ShowGameOver(bool humanWon, string winnerName)
    {
        ShowGameOver(humanWon, winnerName, humanWon ? 1 : 0, 0);
    }

    public void ShowGameOver(bool humanWon, string winnerName, int place, int coinsEarned)
    {
        string head = humanWon ? "YOU WIN!" : winnerName.ToUpper() + " WINS!";
        if (rewardText != null)
        {
            // new look: title on its own, reward in the coin pill, medal / winner picture on top
            if (resultText != null)
            {
                resultText.text = head;
                resultText.color = humanWon ? new Color(0.95f, 0.76f, 0.2f) : Color.white;
            }
            rewardText.text = coinsEarned > 0
                ? Ordinal(place) + " place   +" + coinsEarned
                : (place > 0 ? Ordinal(place) + " place   no reward" : "");
            if (winnerImage != null)
            {
                Sprite pic = humanWon ? winSprite : null;
                if (!humanWon && avatarSprites != null && GameManager.Instance != null)
                    foreach (Player p in GameManager.Instance.players)
                        if (p.playerName == winnerName && p.avatarIndex >= 0 && p.avatarIndex < avatarSprites.Length)
                            pic = avatarSprites[p.avatarIndex];
                winnerImage.sprite = pic;
                winnerImage.enabled = pic != null;
            }
        }
        else if (resultText != null)
        {
            string reward = coinsEarned > 0
                ? Ordinal(place) + " place   +" + coinsEarned + " " + Economy.TokenName
                : (place > 0 ? Ordinal(place) + " place   no reward" : "");
            resultText.text = head +
                (string.IsNullOrEmpty(reward) ? "" : "\n<size=40%>" + reward + "</size>");
        }
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();   // cover the power-up bar / HUD
        }
    }

    // Testing helpers: in Play mode, click the ⋮ menu on the MenuManager component in the Inspector.
    [ContextMenu("Test Game Over - You Win")]
    void TestWin() { ShowGameOver(true, "You", 1, 150); }
    [ContextMenu("Test Game Over - AI Wins")]
    void TestLose()
    {
        string n = (GameManager.Instance != null && GameManager.Instance.players.Count > 1) ? GameManager.Instance.players[1].playerName : "Rail Rat";
        ShowGameOver(false, n, 3, 40);
    }

    static string Ordinal(int n)
    {
        switch (n)
        {
            case 1:  return "1st";
            case 2:  return "2nd";
            case 3:  return "3rd";
            default: return n + "th";
        }
    }

    public void PlayAgain()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }
}
