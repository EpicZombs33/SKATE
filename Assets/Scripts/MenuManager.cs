using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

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
        TourData.ActiveIndex = -1;   // a normal game, not the Tour
        if (difficultyPanel != null) { OpenDifficulty(); return; }
        SceneManager.LoadScene(gameSceneName);
    }

    // ── Difficulty select ──────────────────────────────────────────
    public void OpenDifficulty()
    {
        if (difficultyPanel != null) difficultyPanel.SetActive(true);
        if (mainMenuPanel   != null) mainMenuPanel.SetActive(false);
        BuildOpponentRow();
        RefreshOpponentRow();
    }

    // ── How many skaters you're up against (1-3) ───────────────────
    // Built in code and parked next to the BACK button, so there's nothing to wire
    // up in the Inspector and the existing difficulty cards aren't disturbed.

    [Header("Opponents (optional — built next to BACK if left empty)")]
    [Tooltip("Where the 1 / 2 / 3 picker goes. Leave empty to place it automatically.")]
    public RectTransform opponentRowParent;

    GameObject  opponentRow;
    readonly Image[]    oppFills  = new Image[3];
    readonly TMP_Text[] oppLabels = new TMP_Text[3];

    static readonly Color OppOn      = new Color(0.94f, 0.72f, 0.16f);
    static readonly Color OppOff     = new Color(0.23f, 0.24f, 0.31f);
    static readonly Color OppTextOn  = new Color(0.10f, 0.10f, 0.14f);
    static readonly Color OppTextOff = new Color(0.72f, 0.74f, 0.82f);

    public void SetOpponents1() { SetOpponents(1); }
    public void SetOpponents2() { SetOpponents(2); }
    public void SetOpponents3() { SetOpponents(3); }

    public void SetOpponents(int n)
    {
        GameSettings.Opponents = n;
        RefreshOpponentRow();
    }

    void BuildOpponentRow()
    {
        if (opponentRow != null || difficultyPanel == null) return;

        RectTransform parent = opponentRowParent;
        RectTransform back = null;
        foreach (Transform t in difficultyPanel.GetComponentsInChildren<Transform>(true))
            if (t.name == "DifficultyBackButton") { back = (RectTransform)t; break; }
        // Sit in the same container as the BACK button so the safe-area inset applies.
        if (parent == null && back != null) parent = (RectTransform)back.parent;

        // BACK: left side of the safe area, level with the SELECT DIFFICULTY title.
        if (back != null)
        {
            float titleY = 0.865f;                          // middle of the title's band (0.78 - 0.95)
            Transform title = back.parent != null ? back.parent.Find("DifficultyTitle") : null;
            if (title is RectTransform trt) titleY = (trt.anchorMin.y + trt.anchorMax.y) * 0.5f;
            back.anchorMin = back.anchorMax = new Vector2(0f, titleY);
            back.pivot = new Vector2(0f, 0.5f);
            back.anchoredPosition = new Vector2(96f, 0f);       // clear of the orange panel frame (32 crammed it into the corner)
        }
        if (parent == null) parent = (RectTransform)difficultyPanel.transform;

        TMP_Text sample = difficultyPanel.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = sample != null ? sample.font : null;

        opponentRow = new GameObject("OpponentRow", typeof(RectTransform));
        var row = (RectTransform)opponentRow.transform;
        row.SetParent(parent, false);
        // Was anchored to center + a fixed 560px offset -- fine on the phone this was
        // tuned on, but on a wider/narrower screen (bigger tablets especially) that
        // fixed offset could land past the right edge, cutting this off entirely.
        // Anchoring to the container's own right edge with a safe margin means it can
        // never go off-screen, whatever the container's actual width ends up being.
        // Bottom centre, under the difficulty choices.
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
        row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0f, 32f);
        row.sizeDelta = new Vector2(380f, 152f);

        MakeLabel(row, "Caption", "OPPONENTS", 28f, new Color(0.96f, 0.84f, 0.35f),
                  new Vector2(0f, 122f), new Vector2(380f, 40f), font);

        for (int i = 0; i < 3; i++)
        {
            int count = i + 1;                              // own copy per button
            var btn = new GameObject("Opp" + count, typeof(RectTransform));
            var brt = (RectTransform)btn.transform;
            brt.SetParent(row, false);
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2((i - 1) * 118f, 10f);
            brt.sizeDelta = new Vector2(104f, 92f);

            oppFills[i] = brt.gameObject.AddComponent<Image>();
            brt.gameObject.AddComponent<Button>().onClick.AddListener(() => SetOpponents(count));
            oppLabels[i] = MakeLabel(brt, "Label", count.ToString(), 44f, Color.white,
                                     Vector2.zero, new Vector2(96f, 84f), font);
            oppLabels[i].rectTransform.anchorMin = oppLabels[i].rectTransform.anchorMax =
                oppLabels[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
            oppLabels[i].rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    void RefreshOpponentRow()
    {
        int sel = GameSettings.Opponents;
        for (int i = 0; i < 3; i++)
        {
            bool on = (i + 1) == sel;
            if (oppFills[i]  != null) oppFills[i].color  = on ? OppOn : OppOff;
            if (oppLabels[i] != null) oppLabels[i].color = on ? OppTextOn : OppTextOff;
        }
    }

    TMP_Text MakeLabel(RectTransform parent, string name, string body, float size, Color col,
                       Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = body; t.fontSize = size; t.color = col;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        if (font != null) t.font = font;
        return t;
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
        // Locked until Level 15 + 10 Hard wins, or bought for 7,500 tokens (see ImpossibleUnlock).
        if (!ImpossibleUnlock.IsUnlocked)
        {
            Canvas canvas = difficultyPanel != null ? difficultyPanel.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
            TMP_Text fontSrc = difficultyPanel != null ? difficultyPanel.GetComponentInChildren<TMP_Text>(true) : null;
            ImpossibleUnlock.ShowPopup(canvas, fontSrc);
            return;
        }
        StartGame(Difficulty.Impossible);
    }

    void ClearLockedText() { if (impossibleLockedText != null) impossibleLockedText.text = ""; }

    void StartGame(Difficulty difficulty)
    {
        TourData.ActiveIndex = -1;   // a normal game, not the Tour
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
                if (avatarSprites != null && GameManager.Instance != null)
                {
                    if (humanWon)
                    {
                        Player you = GameManager.Instance.players[0];
                        Sprite mine = AINames.AvatarSprite(you.avatarIndex, avatarSprites);
                        if (mine != null) pic = mine;               // show your own skater instead of the generic medal
                    }
                    else
                    {
                        foreach (Player p in GameManager.Instance.players)
                            if (p.playerName == winnerName && AINames.AvatarSprite(p.avatarIndex, avatarSprites) != null)
                                pic = AINames.AvatarSprite(p.avatarIndex, avatarSprites);
                    }
                }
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
