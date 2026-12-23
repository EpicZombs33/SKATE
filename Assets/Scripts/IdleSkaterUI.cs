using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ambient looping skater shown somewhere on screen (e.g. a corner) to give the
/// board some life between turns. Loops through idle/roll clips continuously.
///
/// This is intentionally NOT the big TrickAnimPanel overlay — it's a small, always-on
/// Image that never dims the screen, so it's fine to leave running the whole game.
///
/// SETUP:
///   1. Add a UI -> Image to your Canvas. Size it small (~120x120) and tuck it in a corner.
///   2. Turn ON "Preserve Aspect" on the Image.
///   3. Attach this script to that Image's GameObject.
///   4. Done — it loads the idle/roll frames from Resources/SkaterAnimations automatically.
///      (Edit "loopFolders" in the Inspector to change which clips it cycles through.)
/// </summary>
[RequireComponent(typeof(Image))]
public class IdleSkaterUI : MonoBehaviour
{
    [Range(4, 24)]
    public int fps = 8;

    [Tooltip("Folders under Resources/SkaterAnimations/ to cycle through, in order.")]
    public string[] loopFolders = { "idle A", "idle B", "roll A" };

    [Header("Visibility")]
    [Tooltip("Adds a soft round spotlight behind the skater so it stands out on a dark background.")]
    public bool  showBackdrop  = true;
    [Tooltip("Spotlight tint. Alpha controls how strong the glow is.")]
    public Color backdropColor = new Color(1f, 0.85f, 0.55f, 0.55f);
    [Tooltip("Spotlight size relative to the skater image (1 = same size; larger = bigger halo).")]
    public float backdropScale = 1.4f;
    [Tooltip("Shifts the spotlight down to sit behind the skater (fraction of height). " +
             "Idle frames usually have empty headroom, so the glow needs to drop a bit.")]
    public float backdropDrop = 0.2f;

    [Header("Board Layers (optional — assign after running Tools > Add Board Layers)")]
    [Tooltip("Deck DESIGN overlay — your hand-drawn graphic, animated in sync ON TOP of the board. " +
             "Loads from Resources/SkaterDeck/<deckStyle>/<folder>/ for the equipped deck. Hidden for Natural.")]
    public Image deckDesignImage;
    [Tooltip("(Optional, unused for now) separate board layer. Resources/SkaterBoard/<folder>/.")]
    public Image boardOverlayImage;
    [Tooltip("(Optional, unused for now) wheels layer, tinted by Wheels color. Resources/SkaterWheels/<folder>/.")]
    public Image wheelsOverlayImage;

    Image img;
    readonly List<Sprite[]> clips       = new List<Sprite[]>();
    readonly List<Sprite[]> boardClips  = new List<Sprite[]>();
    readonly List<Sprite[]> wheelsClips = new List<Sprite[]>();
    readonly List<Sprite[]> deckClips   = new List<Sprite[]>();

    void Awake()
    {
        img = GetComponent<Image>();
        img.preserveAspect = true;

        if (showBackdrop) AddBackdrop();

        foreach (string folder in loopFolders)
        {
            Sprite[] s = LoadFolderSprites(folder);
            if (s == null || s.Length == 0)
            {
                Debug.LogWarning("IdleSkaterUI: no sprites found for '" + folder +
                                 "' in Resources/SkaterAnimations (set the PNGs to Texture Type: Sprite).");
                continue;
            }
            System.Array.Sort(s, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
            clips.Add(s);

            boardClips.Add(LoadBoardSprites(folder));
            wheelsClips.Add(LoadWheelsSprites(folder));
            deckClips.Add(LoadDeckDesignSprites(folder));
        }
    }

    bool pixel;

    void Start()
    {
        // Your pixel skater (with your deck, wheels, trucks and shirt) if their sheets are there
        Sprite[] idle = PixelSkaterAnims.Get(PlayerProfile.Skater, "idle", true);
        if (idle != null && idle.Length > 0)
        {
            Sprite[] roll = PixelSkaterAnims.Get(PlayerProfile.Skater, "roll", true);
            pixel = true;
            clips.Clear(); boardClips.Clear(); wheelsClips.Clear(); deckClips.Clear();
            clips.Add(idle);
            if (roll != null && roll.Length > 0) { clips.Add(roll); clips.Add(roll); }
            fps = 14;
        }

        ApplySkaterSkin();

        // Render order: board layers (back) < character < deck design (front)
        img.transform.SetAsLastSibling();
        if (deckDesignImage != null) deckDesignImage.transform.SetAsLastSibling();

        if (clips.Count > 0) StartCoroutine(Loop());
        else gameObject.SetActive(false);
    }

    void ApplySkaterSkin()
    {
        if (img == null) return;
        ShopItem skin = ShopInventory.GetEquipped(ShopCategory.Skater);
        img.color = (skin != null && !pixel) ? skin.previewColor : Color.white;

        if (boardOverlayImage != null)
            boardOverlayImage.color = Color.white;
        if (wheelsOverlayImage != null)
        {
            ShopItem wheels = ShopInventory.GetEquipped(ShopCategory.Wheels);
            wheelsOverlayImage.color = wheels != null ? wheels.previewColor : Color.white;
        }
        if (deckDesignImage != null)
            deckDesignImage.color = Color.white;
    }

    IEnumerator Loop()
    {
        float frameDur = 1f / Mathf.Max(1, fps);
        int clipIndex = 0;

        while (true)
        {
            Sprite[] clip       = clips[clipIndex];
            Sprite[] boardClip  = clipIndex < boardClips.Count  ? boardClips[clipIndex]  : null;
            Sprite[] wheelsClip = clipIndex < wheelsClips.Count ? wheelsClips[clipIndex] : null;
            Sprite[] deckClip   = clipIndex < deckClips.Count   ? deckClips[clipIndex]   : null;

            if (boardOverlayImage  != null) boardOverlayImage.enabled  = boardClip  != null && boardClip.Length  > 0;
            if (wheelsOverlayImage != null) wheelsOverlayImage.enabled = wheelsClip != null && wheelsClip.Length > 0;
            if (deckDesignImage    != null) deckDesignImage.enabled    = deckClip   != null && deckClip.Length   > 0;

            int fi = 0;
            foreach (Sprite frame in clip)
            {
                if (img != null) img.sprite = frame;
                if (boardOverlayImage  != null && boardClip  != null && fi < boardClip.Length)
                    boardOverlayImage.sprite  = boardClip[fi];
                if (wheelsOverlayImage != null && wheelsClip != null && fi < wheelsClip.Length)
                    wheelsOverlayImage.sprite = wheelsClip[fi];
                if (deckDesignImage    != null && deckClip   != null && fi < deckClip.Length)
                    deckDesignImage.sprite    = deckClip[fi];
                fi++;
                yield return new WaitForSeconds(frameDur);
            }
            clipIndex = (clipIndex + 1) % clips.Count;
        }
    }

    // Spawns a soft round spotlight directly behind the skater so a dark character
    // doesn't disappear into a dark background.
    void AddBackdrop()
    {
        RectTransform rt = GetComponent<RectTransform>();
        if (rt.parent == null) return;

        GameObject bg = new GameObject("IdleSpotlight", typeof(RectTransform), typeof(Image));
        RectTransform brt = bg.GetComponent<RectTransform>();
        brt.SetParent(rt.parent, false);
        brt.anchorMin        = rt.anchorMin;
        brt.anchorMax        = rt.anchorMax;
        brt.pivot            = rt.pivot;
        brt.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -rt.sizeDelta.y * backdropDrop);
        brt.sizeDelta        = rt.sizeDelta * backdropScale;

        Image bgImg = bg.GetComponent<Image>();
        bgImg.sprite        = MakeSpotlightSprite(128);   // soft radial glow
        bgImg.color         = backdropColor;              // tint + strength (via alpha)
        bgImg.raycastTarget = false;

        // Draw it just behind this skater image
        brt.SetSiblingIndex(rt.GetSiblingIndex());
    }

    // Builds a white radial-gradient sprite (fuller center fading to transparent edge).
    // The Image's color tints it, turning it into a soft colored spotlight.
    static Sprite MakeSpotlightSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float radius = size * 0.5f;
        Vector2 center = new Vector2(radius, radius);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / radius; // 0 center -> 1 edge
                float a = Mathf.Clamp01(1f - dist);
                a *= a;   // ease: fuller core, soft fade at the rim
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ── Board / Wheels loaders ────────────────────────────────────────────────

    Sprite[] LoadBoardSprites(string folder)
    {
        if (boardOverlayImage == null) return null;
        ShopItem deck    = ShopInventory.GetEquipped(ShopCategory.Deck);
        string styleSlug = (deck != null && deck.id != "deck_natural")
            ? deck.id.Replace("deck_", "") + "/"
            : "";
        if (styleSlug.Length > 0)
        {
            Sprite[] s = TryBoardFolder("SkaterBoard/" + styleSlug + folder);
            if (s != null) return s;
        }
        return TryBoardFolder("SkaterBoard/" + folder);
    }

    Sprite[] LoadWheelsSprites(string folder)
    {
        if (wheelsOverlayImage == null) return null;
        return TryBoardFolder("SkaterWheels/" + folder);
    }

    // Deck DESIGN overlay disabled — the whole board swaps per deck instead (cleaner).
    Sprite[] LoadDeckDesignSprites(string folder) => null;


    static Sprite[] TryBoardFolder(string path)
    {
        string[] variants = { path, path.ToLower(), path.Replace(" ", "_"), path.Replace(" ", "-"), path.Replace(" ", "") };
        foreach (string v in variants)
        {
            Sprite[] s = Resources.LoadAll<Sprite>(v);
            if (s != null && s.Length > 0)
            {
                System.Array.Sort(s, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
                return s;
            }
        }
        return null;
    }

    // The board IS the deck skin: load the equipped deck's full-board variant first
    // (SkaterAnimations/<style>/<folder>/), else the default (SkaterAnimations/<folder>/).
    Sprite[] LoadFolderSprites(string folder)
    {
        ShopItem deck = ShopInventory.GetEquipped(ShopCategory.Deck);
        if (deck != null && deck.id != "deck_natural")
        {
            string style = deck.id.Replace("deck_", "");
            Sprite[] skinned = LoadAnimSubfolder(style + "/" + folder);
            if (skinned != null) return skinned;
        }
        return LoadAnimSubfolder(folder);
    }

    // Same tolerant loader as TrickAnimationUI: tries case / spacing / separator variants.
    Sprite[] LoadAnimSubfolder(string sub)
    {
        const string dir = "SkaterAnimations/";
        string[] candidates =
        {
            sub,
            sub.ToLower(),
            sub.Replace(" ", ""),
            sub.ToLower().Replace(" ", ""),
            sub.Replace(" ", "_"),
            sub.Replace(" ", "-"),
        };

        foreach (string c in candidates)
        {
            Sprite[] s = Resources.LoadAll<Sprite>(dir + c);
            if (s != null && s.Length > 0) return s;
        }
        return null;
    }
}
