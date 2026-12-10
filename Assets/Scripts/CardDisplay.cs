using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Card visual layout:
///
///   [HEADER - colored strip]   TYPE LABEL        ICON
///   [ART AREA - dark tinted]   sprite or fallback icon + "ART PLACEHOLDER"
///   [CARD NAME - bold white]
///   [DESCRIPTION - small muted]
///   [FOOTER BADGE - colored]   action hint text
///
/// PREFAB HIERARCHY  (root size: 130 x 200):
///
///   CardPrefab
///     Image (dark bg #111827) + Button + CardDisplay
///     ├── Header          Image, height 34, anchor top-stretch
///     │   ├── TypeLabel   TMP  left-aligned, 10px bold, white
///     │   └── TypeIcon    TMP  right-aligned, 14px bold, white
///     ├── ArtArea         Image, height 80, margin 6px sides, anchor below header
///     │   ├── ArtImage    Image, stretch-fill, Preserve Aspect ON
///     │   └── FallbackIcon TMP  centered, 36px bold, hidden when art present
///     ├── CardNameText    TMP  center, 13px bold, white
///     ├── DescText        TMP  center, 9px, white 50% alpha, word-wrap ON
///     └── Footer          Image, height 26, anchor bottom-stretch
///         └── FooterLabel TMP  center, 9px bold, white
///
/// Wire all fields in the Inspector after building the hierarchy above.
/// </summary>
public class CardDisplay : MonoBehaviour
{
    [Header("Header")]
    public Image    header;
    public TMP_Text typeLabel;      // "TRICK"  "OBSTACLE"  "RECOVERY"  "SPECIAL"
    public TMP_Text typeIcon;       // ★  ▲  +  ◆

    [Header("Art Area")]
    public Image    artArea;        // background of the art box (darker tint)
    public Image    artImage;       // the actual sprite — hidden when null
    public TMP_Text fallbackIcon;   // shown only when no sprite is assigned

    [Header("Card Info")]
    public TMP_Text cardNameText;
    public TMP_Text descText;

    [Header("Footer")]
    public Image    footer;
    public TMP_Text footerLabel;

    [Header("Body Font (assign LiberationSans SDF for crisp small text)")]
    public TMPro.TMP_FontAsset bodyFont;

    CardData cardData;

    // ── Palette ──────────────────────────────────────────────────────────
    static readonly Color BgDark   = new Color(0.067f, 0.094f, 0.153f); // #111827

    // Type accent colors
    static readonly Color CTrick   = new Color(0.220f, 0.420f, 0.910f); // blue   #3864E8
    static readonly Color CObs     = new Color(0.780f, 0.150f, 0.150f); // red    #C72626
    static readonly Color CRec     = new Color(0.133f, 0.545f, 0.133f); // green  #228B22
    static readonly Color CSpe     = new Color(0.710f, 0.510f, 0.090f); // amber  #B58217

    // Art area background — darker version of each type color
    static readonly Color ArtTrick = new Color(0.047f, 0.110f, 0.260f);
    static readonly Color ArtObs   = new Color(0.220f, 0.047f, 0.047f);
    static readonly Color ArtRec   = new Color(0.047f, 0.180f, 0.047f);
    static readonly Color ArtSpe   = new Color(0.220f, 0.150f, 0.020f);

    static readonly Color White50  = new Color(1f, 1f, 1f, 0.50f);
    static readonly Color White    = Color.white;

    // ── Per-trick accent colors (left badge, border tint) ────────────────
    /// <summary>Public so the Wildcard picker can color its buttons to match the cards.</summary>
    public static Color TrickAccent(string name)
    {
        switch (name)
        {
            case "Ollie":        return new Color(0.28f, 0.55f, 1.00f); // sky blue
            case "Kickflip":     return new Color(0.22f, 0.42f, 0.91f); // blue
            case "Heelflip":     return new Color(0.82f, 0.72f, 0.08f); // yellow
            case "Pop-Shove-It": return new Color(0.55f, 0.25f, 0.95f); // purple
            case "Impossible":   return new Color(0.90f, 0.18f, 0.50f); // pink-red
            case "50-50 Grind":  return new Color(0.95f, 0.45f, 0.10f); // orange
            case "5-0 Grind":    return new Color(0.90f, 0.25f, 0.10f); // red-orange
            case "Noseslide":    return new Color(0.10f, 0.72f, 0.72f); // teal
            case "Nosegrind":    return new Color(0.10f, 0.55f, 0.95f); // cyan-blue
            case "Tail Grab":    return new Color(0.20f, 0.78f, 0.30f); // green
            case "Wildcard":     return new Color(0.90f, 0.40f, 0.95f); // magenta
            default:             return CTrick;
        }
    }

    // ── Public API ────────────────────────────────────────────────────────
    public void SetCard(CardData data)
    {
        cardData = data;

        Color accent  = Accent(data);
        Color artBg   = ArtBg(data.cardType);

        // Card theme (shop): tint the card's base background.
        Image rootImg = GetComponent<Image>();
        if (rootImg != null)
        {
            ShopItem theme = ShopInventory.GetEquipped(ShopCategory.CardTheme);
            if (theme != null) rootImg.color = theme.previewColor;
        }

        // Header
        if (header    != null) header.color = accent;
        if (typeLabel != null)
        {
            typeLabel.text                = TypeLabelText(data);
            typeLabel.color               = White;
            typeLabel.enableAutoSizing    = false;
            typeLabel.fontSize            = 11;
            typeLabel.fontStyle           = TMPro.FontStyles.Bold;
        }
        if (typeIcon != null)
        {
            typeIcon.text             = TypeIconText(data);
            typeIcon.color            = White;
            typeIcon.enableAutoSizing = false;
            typeIcon.fontSize         = 13;
        }

        // Art area background
        if (artArea != null) artArea.color = artBg;

        // Sprite art — look up from CardArtLibrary if present
        Sprite art = null;
        if (CardArtLibrary.Instance != null)
            art = CardArtLibrary.Instance.GetArt(data.cardName);

        bool hasArt = art != null;
        if (artImage != null)
        {
            artImage.gameObject.SetActive(hasArt);
            if (hasArt) artImage.sprite = art;
        }
        if (fallbackIcon != null)
        {
            fallbackIcon.gameObject.SetActive(!hasArt);
            if (!hasArt)
            {
                // <nobr> prevents "PLACEHOLDER" from splitting across lines
                fallbackIcon.text             = FallbackIcon(data) + "\n<size=38%><nobr>NO ART</nobr></size>";
                fallbackIcon.color            = FallbackColor(accent);
                fallbackIcon.enableAutoSizing = false;
                fallbackIcon.fontSize         = 32;
            }
        }

        // Card name — bold, clean readable font
        if (cardNameText != null)
        {
            if (bodyFont != null) cardNameText.font = bodyFont;
            cardNameText.text             = data.cardName;
            cardNameText.color            = White;
            cardNameText.enableAutoSizing = false;
            cardNameText.fontSize         = 13;
            cardNameText.fontStyle        = TMPro.FontStyles.Bold;
        }

        // Description — clean readable font, white
        if (descText != null)
        {
            if (bodyFont != null) descText.font = bodyFont;
            descText.text             = FullDesc(data);
            descText.color            = Color.white;
            descText.enableAutoSizing = false;
            descText.fontSize         = 11;
        }

        // Footer
        if (footer      != null) footer.color = accent;
        if (footerLabel != null)
        {
            footerLabel.text             = FooterText(data);
            footerLabel.enableAutoSizing = false;
            footerLabel.fontSize         = 9;
            footerLabel.fontStyle        = TMPro.FontStyles.Bold;
        }

        UpdateTierBadge(data);
    }

    // BASIC / STREET / PRO badge in the top-right corner of the art box (trick cards only).
    // Pixel art from Resources/FX/badge_*.png, sized from the art box so it fits any card size.
    Image tierBadge;
    void UpdateTierBadge(CardData data)
    {
        bool show = data.cardType == CardType.Trick && data.cardName != "Wildcard" && artArea != null;
        if (!show) { if (tierBadge != null) tierBadge.gameObject.SetActive(false); return; }

        LandingChance.Tier tier = LandingChance.TierOf(data.cardName);
        string file = tier == LandingChance.Tier.Basic ? "badge_basic" : tier == LandingChance.Tier.Street ? "badge_street" : "badge_pro";
        Sprite s = Resources.Load<Sprite>("FX/" + file);
        if (s == null) { if (tierBadge != null) tierBadge.gameObject.SetActive(false); return; }

        if (tierBadge == null)
        {
            var go = new GameObject("TierBadge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(artArea.transform, false);
            tierBadge = go.GetComponent<Image>();
            tierBadge.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        }
        tierBadge.gameObject.SetActive(true);
        tierBadge.transform.SetAsLastSibling();
        tierBadge.sprite = s;
        var r = (RectTransform)tierBadge.transform;
        float h = Mathf.Max(6f, artArea.rectTransform.rect.height * 0.2f);
        r.sizeDelta = new Vector2(h * s.rect.width / Mathf.Max(1f, s.rect.height), h);
        r.anchoredPosition = new Vector2(-h * 0.2f, -h * 0.2f);
    }

    public CardData GetCardData() => cardData;

    // Tap-to-play is intentionally disabled — cards are played ONLY by dragging them
    // onto the discard pile. This method is kept (and empty) so the prefab's Button
    // OnClick still resolves to a valid method instead of erroring.
    public void OnCardClicked()
    {
    }

    // ── Helpers ───────────────────────────────────────────────────────────
    // One color per card type: all tricks blue, all obstacles red, all recovery green,
    // all specials amber. (Per-trick colors removed by request.)
    Color Accent(CardData d)
    {
        switch (d.cardType)
        {
            case CardType.Trick:    return CTrick;
            case CardType.Obstacle: return CObs;
            case CardType.Recovery: return CRec;
            case CardType.Special:  return CSpe;
            default:                return Color.grey;
        }
    }

    Color ArtBg(CardType t)
    {
        switch (t)
        {
            case CardType.Trick:    return ArtTrick;
            case CardType.Obstacle: return ArtObs;
            case CardType.Recovery: return ArtRec;
            case CardType.Special:  return ArtSpe;
            default:                return BgDark;
        }
    }

    string TypeLabelText(CardData d)
    {
        switch (d.cardType)
        {
            case CardType.Trick:    return "TRICK";
            case CardType.Obstacle: return "OBSTACLE";
            case CardType.Recovery: return "RECOVERY";
            case CardType.Special:  return "SPECIAL";
            default:                return d.cardType.ToString().ToUpper();
        }
    }

    string TypeIconText(CardData d)
    {
        switch (d.cardType)
        {
            case CardType.Trick:    return "*";
            case CardType.Obstacle: return "!";
            case CardType.Recovery: return "+";
            case CardType.Special:  return "<>";
            default:                return "?";
        }
    }

    string FallbackIcon(CardData d)
    {
        // Recovery cards show "+N" from data, so any card name works.
        if (d.cardType == CardType.Recovery) return "+" + d.recoveryAmount;

        switch (d.cardName)
        {
            case "Ollie":          return "^";
            case "Kickflip":       return "<>";
            case "Heelflip":       return "><";
            case "Pop-Shove-It":   return "()";
            case "Impossible":     return "*";
            case "50-50 Grind":    return "//";
            case "5-0 Grind":      return "5-0";
            case "Noseslide":      return "NS";
            case "Nosegrind":      return "NG";
            case "Tail Grab":      return "TG";
            case "Wildcard":       return "ANY";
            case "Work Zone":      return "/\\";
            case "Police":         return "!!";
            case "Granny Crossing":return "GX";
            case "Grocery Cart":   return "GC";
            case "Gravel":         return ":::";
            case "Recovery 1":     return "+1";
            case "Recovery 2":     return "+1";
            case "Recovery 3":     return "+1";
            case "Recovery 4":     return "+1";
            case "Recovery 5":     return "+1";
            case "Recovery 6":     return "+1";
            case "Recover 3":      return "+3";
            case "Safe Card":      return "[S]";
            case "Break the Law":  return "[X]";
            case "Swap":           return "SWP";
            default:               return "?";
        }
    }

    Color FallbackColor(Color accent)
    {
        // Brighten accent slightly for the icon so it pops on the dark art bg
        return new Color(
            Mathf.Min(accent.r + 0.35f, 1f),
            Mathf.Min(accent.g + 0.35f, 1f),
            Mathf.Min(accent.b + 0.35f, 1f)
        );
    }

    string FullDesc(CardData d)
    {
        // Recovery cards describe themselves from data, so any card name works.
        if (d.cardType == CardType.Recovery)
            return "Recover " + d.recoveryAmount + " letter" + (d.recoveryAmount > 1 ? "s" : "") +
                   ".\nNeeds: " + d.requiredTrickCard + " in your hand (it gets discarded)";

        switch (d.cardName)
        {
            case "Ollie":          return "Pop the board into the air.";
            case "Kickflip":       return "Flip the board 360°.";
            case "Heelflip":       return "Heel-flip the board.";
            case "Pop-Shove-It":   return "Spin the board 180°.";
            case "Impossible":     return "Wrap board around back foot.";
            case "50-50 Grind":    return "Grind both trucks on the rail.";
            case "5-0 Grind":      return "Grind on the back truck only.";
            case "Noseslide":      return "Slide on the nose of the board.";
            case "Nosegrind":      return "Grind on the front truck.";
            case "Tail Grab":      return "Grab the tail mid-air.";
            case "Wildcard":       return "Lead it and call any trick. Or play it to match anything.";
            case "Work Zone":      return "Blocks the next player from a trick.";
            case "Granny Crossing":return "Next player loses their turn.";
            case "Grocery Cart":   return "Blocks the next TWO players.";
            case "Gravel":         return "Next player wipes out — takes a letter!";
            case "Police":         return "Blocks next player.\nCounter: Break the Law";
            case "Recovery 1":     return "Recover 1 letter.\nNeeds: Ollie";
            case "Recovery 2":     return "Recover 1 letter.\nNeeds: Pop-Shove-It";
            case "Recovery 3":     return "Recover 1 letter.\nNeeds: Impossible";
            case "Recovery 4":     return "Recover 1 letter.\nNeeds: 50-50 Grind";
            case "Recovery 5":     return "Recover 1 letter.\nNeeds: Noseslide";
            case "Recovery 6":     return "Recover 1 letter.\nNeeds: Tail Grab";
            case "Recover 3":      return "Recover 3 letters. No card needed.";
            case "Safe Card":      return "Cancel any active trick.";
            case "Break the Law":  return "Counter a Police card.";
            case "Swap":           return "Trade hands with a random opponent.";
            default:               return d.description;
        }
    }

    string FooterText(CardData d)
    {
        switch (d.cardType)
        {
            case CardType.Trick:
                if (d.cardName == "Wildcard") return "Matches any trick";
                {
                    // tier + your landing chance right now (difficulty, Board Wax, safety net)
                    Player you = (GameManager.Instance != null && GameManager.Instance.players != null &&
                                  GameManager.Instance.players.Count > 0) ? GameManager.Instance.players[0] : null;
                    return LandingChance.ChanceFor(you, d.cardName) + "% to land";   // tier is on the badge
                }
            case CardType.Obstacle:
                switch (d.cardName)
                {
                    case "Police":          return "Counter: Break the Law";
                    case "Gravel":          return "Next player +1 letter";
                    case "Granny Crossing": return "Skip next player";
                    case "Grocery Cart":    return "Blocks 2 players";
                    default:                return "Blocks next player";
                }
            case CardType.Recovery: return "Requires trick card";
            case CardType.Special:
                if (d.cardName == "Break the Law") return "Counters Police only";
                if (d.cardName == "Recover 3")     return "Recover 3 letters";
                if (d.cardName == "Swap")          return "Trade hands";
                return "Cancels any trick"; // Safe Card
            default: return "";
        }
    }
}
