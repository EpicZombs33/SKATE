using UnityEngine;
using TMPro;

/// <summary>
/// Displays each player's S-K-A-T-E progress.
///
/// INSPECTOR WIRING (this is what "finishing connecting" means):
///   playerLettersText → Text inside the human player's bottom panel
///   ai1LettersText    → Text inside AI 1's top panel
///   ai2LettersText    → Text inside AI 2's left panel
///   ai3LettersText    → Text inside AI 3's right panel
///
/// Each text object should have RichText enabled in its TextMeshPro settings.
/// </summary>
public class LetterTrackerUI : MonoBehaviour
{
    public static LetterTrackerUI Instance;

    [Header("Assign one TMP text per player panel")]
    [Tooltip("Human bottom panel")]
    public TextMeshProUGUI playerLettersText;
    public bool playerTwoLines = false;   // "YOU" on top, letters underneath (for the plate)

    [Tooltip("AI 1 top panel")]
    public TextMeshProUGUI ai1LettersText;

    [Tooltip("AI 2 left panel")]
    public TextMeshProUGUI ai2LettersText;

    [Tooltip("AI 3 right panel")]
    public TextMeshProUGUI ai3LettersText;

    [Header("AI name labels (AI 1, AI 2, AI 3) — show each AI's nickname")]
    public TMP_Text[] aiNameTexts = new TMP_Text[3];

    [Header("AI avatar pictures (AI 1, AI 2, AI 3) + the 6 avatar sprites in AINames.Avatars order")]
    public UnityEngine.UI.Image[] aiAvatarImages = new UnityEngine.UI.Image[3];
    public Sprite[] avatarSprites;
    [Tooltip("Your own avatar picture in your seat (bottom left)")]
    public UnityEngine.UI.Image playerAvatarImage;

    // Letters per seat that were just taken but whose stamp hasn't slammed down yet (TableJuice).
    // They stay grey until the slam, so the tracker doesn't give it away early.
    public static readonly int[] Held = new int[4];
    public static readonly float[] HeldAt = new float[4];

    void Awake()
    {
        Instance = this;
        for (int i = 0; i < Held.Length; i++) Held[i] = 0;
    }

    // safety net: if a stamp never gets to play, fill the letter in anyway after a few seconds
    void Update()
    {
        bool busy = TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.IsPlaying;
        bool over = GameManager.Instance != null && GameManager.Instance.gameOver;
        bool changed = false;
        for (int i = 0; i < Held.Length; i++)
            if (Held[i] > 0 && (over || (!busy && Time.unscaledTime - HeldAt[i] > 8f))) { Held[i] = 0; changed = true; }
        if (changed) UpdateLetters();
    }

    /// <summary>
    /// Refreshes all four letter displays. Safe to call even if
    /// some text references aren't assigned yet.
    /// </summary>
    public void UpdateLetters()
    {
        if (GameManager.Instance == null) return;

        var players = GameManager.Instance.players;

        if (aiNameTexts != null)
            for (int i = 0; i < aiNameTexts.Length; i++)
                if (aiNameTexts[i] != null && players.Count > i + 1)
                    aiNameTexts[i].text = players[i + 1].playerName;

        if (aiAvatarImages != null && avatarSprites != null)
            for (int i = 0; i < aiAvatarImages.Length; i++)
            {
                if (aiAvatarImages[i] == null || players.Count <= i + 1) continue;
                int a = players[i + 1].avatarIndex;
                { var spr = AINames.AvatarSprite(a, avatarSprites); if (spr != null) aiAvatarImages[i].sprite = spr; }
            }

        if (playerAvatarImage != null && avatarSprites != null && players.Count > 0)
        {
            int a = players[0].avatarIndex;
            { var spr = AINames.AvatarSprite(a, avatarSprites); if (spr != null) playerAvatarImage.sprite = spr; }
        }

        if (players.Count > 0 && playerLettersText != null)
            playerLettersText.text = playerTwoLines
                ? players[0].playerName.ToUpper() + "\n" + GetLetterDisplay(players[0])
                : players[0].playerName.ToUpper() + ": " + GetLetterDisplay(players[0]);

        if (players.Count > 1 && ai1LettersText != null)
            ai1LettersText.text = GetLetterDisplay(players[1]);

        if (players.Count > 2 && ai2LettersText != null)
            ai2LettersText.text = GetLetterDisplay(players[2]);

        if (players.Count > 3 && ai3LettersText != null)
            ai3LettersText.text = GetLetterDisplay(players[3]);
    }

    /// <summary>
    /// Builds a rich-text string like:
    ///   <color=red>S</color> <color=red>K</color> <color=#555>_</color> ...
    /// Eliminated players show all 5 letters dimmed with an OUT tag.
    /// </summary>
    string GetLetterDisplay(Player player)
    {
        string[] letters = { "S", "K", "A", "T", "E" };
        string display = "";

        int seat = GameManager.Instance != null ? GameManager.Instance.players.IndexOf(player) : -1;
        bool over = GameManager.Instance != null && GameManager.Instance.gameOver;   // match over: show every letter now
        int held = !over && seat >= 0 && seat < Held.Length ? Held[seat] : 0;
        int shown = Mathf.Max(0, player.lettersObtained.Count - held);
        bool outNow = player.isEliminated && held == 0;
        string earned = EarnedHex(outNow);

        for (int i = 0; i < 5; i++)
        {
            if (i < shown)
            {
                // Earned letter — colored by the equipped tracker skin (dimmer if eliminated)
                display += "<color=" + earned + "><b>" + letters[i] + "</b></color> ";
            }
            else
            {
                // Not earned yet — the letter in dim grey, so you can read S K A T E at a glance
                string color = outNow ? "#3A3D48" : "#5F6475";
                display += "<color=" + color + "><b>" + letters[i] + "</b></color> ";
            }
        }

        // Tag eliminated players so it's obvious at a glance
        if (outNow)
            display += "<size=60%><color=" + EarnedHex(true) + "> OUT</color></size>";

        return display.TrimEnd();
    }

    // Color for earned letters, from the equipped tracker skin (dimmed if eliminated).
    string EarnedHex(bool eliminated)
    {
        ShopItem skin = ShopInventory.GetEquipped(ShopCategory.TrackerSkin);
        Color c = skin != null ? skin.previewColor : new Color(1f, 0.2f, 0.2f);
        if (eliminated) c *= 0.6f;
        return "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
