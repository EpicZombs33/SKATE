using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Top-level in-game UI: the status text, the Take Letter / End Turn buttons, and
/// the turn state (whose turn it is). Bridges button clicks to HandUIManager/TurnManager
/// and shows whose turn it is plus prompts ("Match the Kickflip...", "Your turn!").
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    public Button takeLetterButton;
    public Button endTurnButton;
    public TextMeshProUGUI statusText;
    public Button restartButton;
    private bool isPlayerTurn = false;

    void Awake()
    {
        Instance = this;
        // Run these in Awake (before any Start) so GameManager.SetPlayerTurn(true)'s
        // "Your turn!" status and button state win the race instead of being overwritten.
        if (endTurnButton != null) endTurnButton.gameObject.SetActive(false);
        UpdateStatus("Setting up game...");
    }

    void Start()
    {
        takeLetterButton.onClick.AddListener(OnTakeLetterClicked);
        endTurnButton.onClick.AddListener(OnEndTurnClicked);
        restartButton.gameObject.SetActive(false);
        restartButton.onClick.AddListener(OnRestartClicked);
    }

    void OnTakeLetterClicked()
    {
        if (!isPlayerTurn) return;
        if (TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying) return;
        SoundManager.Instance?.PlayButtonClick();

        Player human = GameManager.Instance.players[0];
        TurnManager tm = GameManager.Instance.turnManager;

        // Defense in depth: taking a letter is only valid when declining an active trick.
        if (tm.GetLastTrickPlayed() == null)
        {
            SoundManager.Instance?.PlayCardDenied();
            UpdateStatus("No trick to answer — play a card instead.");
            return;
        }

        tm.TakeLetterInstead(human);
        HandUIManager.Instance.NotifyLetterTaken();
        HandUIManager.Instance.RefreshHand();
        LetterTrackerUI.Instance.UpdateLetters();

        // If that letter knocked us out, the turn is over immediately — no bonus card.
        if (human.isEliminated)
        {
            UpdateStatus("You're out — you spelled S-K-A-T-E!");
            SetPlayerTurn(false);
            GameManager.Instance.EndTurn();
            return;
        }

        // Can't take another letter this turn
        takeLetterButton.interactable = false;

        // In a 1v1, taking a letter doesn't end your turn — you can fight back with a trick.
        if (tm.LastTakeRedealt)
            UpdateStatus("Letter taken! You had no playable cards, so you got a new hand.");
        else if (GameManager.Instance.IsOneVOne())
            UpdateStatus("Letter taken! It's 1v1 — you can still play a trick to fight back, or End Turn.");
        else
            UpdateStatus("Letter taken! Play a card or click End Turn.");
    }

    // Called by HandUIManager after the player plays their main card
    public void DisableTakeLetter()
    {
        takeLetterButton.interactable = false;
    }

    void OnEndTurnClicked()
    {
        if (!isPlayerTurn) return;
        SoundManager.Instance?.PlayButtonClick();
        HandUIManager.Instance.OnEndTurnClicked();
    }

    public void SetPlayerTurn(bool isTurn)
    {
        isPlayerTurn = isTurn;
        endTurnButton.gameObject.SetActive(isTurn);

        TurnManager tm = (GameManager.Instance != null) ? GameManager.Instance.turnManager : null;

        // Take Letter only applies when there's an active trick to decline — not on a free turn.
        CardData activeTrick = (isTurn && tm != null) ? tm.GetLastTrickPlayed() : null;
        bool blocked         = (isTurn && tm != null) && tm.IsNextPlayerBlocked();
        takeLetterButton.interactable = isTurn && activeTrick != null;

        if (isTurn)
        {
            SoundManager.Instance?.PlayTurnStart();
            JuiceFX.YourTurn();
            HandUIManager.Instance.StartPlayerTurn();

            if (blocked)
                UpdateStatus("You're blocked! Play a card that glows green, or end your turn.");
            else if (activeTrick != null)
                UpdateStatus("Match the " + activeTrick.cardName + " or take a letter. Cards that glow green can be played.");
            else
                UpdateStatus("Your turn! Play a card or use a Recovery.");
        }
        else
        {
            if (!GameManager.Instance.gameOver)
                UpdateStatus("AI is thinking...");
        }
    }

    public void UpdateStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }

    void OnRestartClicked()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    public void ShowRestartButton()
    {
        restartButton.gameObject.SetActive(true);
    }
}
