using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class TrickAnimEntry
{
    public string   trickName;
    public string   folder;        // subfolder name — used to load board layers at play time
    public Sprite[] frames;
    public Sprite[] boardFrames;   // board overlay (null = no art yet)
    public Sprite[] wheelsFrames;  // wheels overlay (null = no art yet)
    public Sprite[] deckFrames;    // deck DESIGN overlay — your art, animated in sync (null = default/natural)
    [Range(6, 30)]
    public int      fps = 12;
}

/// <summary>
/// Plays a skater-girl sprite animation for tricks (PlayTrickAnimation) and for
/// game-event reactions like falls, blocks, and wins (PlayEvent).
///
/// SCENE SETUP:
///   1. Create an empty UI Panel called "TrickAnimPanel" in your Canvas.
///      Anchor center, size ~400x400. Add a CanvasGroup component to it.
///   2. Add a child Image called "CharacterImage" — stretch to fill the panel.
///      Set Image Type to Simple, Preserve Aspect ON.
///   3. Add a child TMP_Text called "TrickLabel" — anchor bottom-center,
///      Height 50, font size 28, center aligned, white, bold.
///   4. Attach this script to TrickAnimPanel.
///   5. Assign characterImage and trickLabel in the Inspector.
///
/// SPRITE SETUP (do this once):
///   In Windows Explorer, copy these folders from the Skater Girl asset's
///   "PNG Image Sequence" folder into  Assets/Resources/SkaterAnimations/:
///       ollie        kick flip      heel flip      No comply      indy grab
///   Then in Unity, select all PNGs inside each folder and set their
///   Texture Type to "Sprite (2D and UI)" in the Inspector → Apply.
///   The script loads them automatically — no manual dragging needed.
/// </summary>
public class TrickAnimationUI : MonoBehaviour
{
    public static TrickAnimationUI Instance;

    // True while any animation (trick or reaction) is on screen — used to gate turn advancement
    public bool IsPlaying { get; private set; }

    [Header("UI References")]
    public Image    characterImage;
    public TMP_Text trickLabel;

    [Header("Board Layers (optional — assign after running Tools > Add Board Layers)")]
    [Tooltip("Deck DESIGN overlay — your hand-drawn graphic, animated in sync ON TOP of the board. " +
             "Loads from Resources/SkaterDeck/<deckStyle>/<trick>/ for the equipped deck. Hidden for Natural.")]
    public Image deckDesignImage;
    [Tooltip("(Optional, unused for now) separate board layer. Resources/SkaterBoard/<trick>/.")]
    public Image boardOverlayImage;
    [Tooltip("(Optional, unused for now) wheels layer, tinted by Wheels color. Resources/SkaterWheels/<trick>/.")]
    public Image wheelsOverlayImage;

    [Header("Timing")]
    public float preDelay           = 0.6f;  // pause after card play before animation shows
    public float holdAfterAnimation = 0.5f;
    public float fadeTime           = 0.3f;

    // Loaded at startup from Resources/SkaterAnimations/
    TrickAnimEntry[] trickAnimations;

    // Event reaction clips (fall, victory, hit obstacle, ...) — loaded on demand and cached
    readonly Dictionary<string, Sprite[]> eventCache = new Dictionary<string, Sprite[]>();

    // Maps card name → subfolder name inside Resources/SkaterAnimations/
    static readonly Dictionary<string, string> FolderMap = new Dictionary<string, string>
    {
        { "Ollie",        "ollie"      },
        { "Kickflip",     "kick flip"  },
        { "Heelflip",     "heel flip"  },
        { "Pop-Shove-It", "pop shove it" },  // folder is pop_shove_it — underscore variant is tried automatically
        { "Impossible",   "impossible"  },
        { "50-50 Grind",  "50-50 grind"},
        { "5-0 Grind",    "5-0 grind"  },
        { "Noseslide",    "noseslide"  },
        { "Nosegrind",    "nosegrind"  },
        { "Tail Grab",    "tail grab"  },
    };

    CanvasGroup canvasGroup;
    TMP_Text    subLabel;                 // "YOU" / "RAD RHONDA" under the trick name
    RectTransform burst;                  // spinning rays behind the board
    Image       burstImage;
    static Sprite burstSprite;

    // Pixel-art sunburst made in code: 16 rays, alternating orange / yellow, fading out in steps.
    static Sprite MakeBurstSprite()
    {
        const int N = 96; const int rays = 16;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[N * N];
        float c = (N - 1) / 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / c;              // 0 center .. 1 edge
                float ang = Mathf.Atan2(dy, dx) + Mathf.PI;               // 0 .. 2pi
                int ray = Mathf.FloorToInt(ang / (2f * Mathf.PI / rays)) % rays;
                float fade = Mathf.Clamp01(1f - r);
                fade = Mathf.Floor(fade * 4f) / 4f;                        // stepped, pixel-art style
                bool even = ray % 2 == 0;
                float a = fade * (even ? 0.85f : 0.55f);
                if (r < 0.22f) a = Mathf.Max(a, 0.75f);                   // warm core
                Color32 col = even ? new Color32(255, 150, 30, 255) : new Color32(255, 214, 70, 255);
                col.a = (byte)(255 * a);
                px[y * N + x] = col;
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 8f);
    }

    // Soft dark spot (pixel-stepped) that quiets the piles behind the burst.
    static Sprite MakeShadeSprite()
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[N * N];
        float c = (N - 1) / 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - r);
                a = Mathf.Floor(a * 5f) / 5f;
                px[y * N + x] = new Color32(10, 10, 20, (byte)(255 * Mathf.Min(0.85f, a * 1.4f)));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 8f);
    }

    RectTransform shade;
    static Sprite shadeSprite;

    // keep the burst (and its dark spot) centered on the board
    void CenterBurst()
    {
        if (characterImage == null) return;
        Vector3 world = characterImage.rectTransform.TransformPoint(characterImage.rectTransform.rect.center);
        Vector3 local = transform.InverseTransformPoint(world);
        if (burst != null) burst.localPosition = local;
        if (shade != null) shade.localPosition = local;
    }

    void BuildBurst()
    {
        if (shadeSprite == null) shadeSprite = MakeShadeSprite();
        var sg = new GameObject("BurstShade", typeof(RectTransform), typeof(Image));
        shade = (RectTransform)sg.transform;
        shade.SetParent(transform, false);
        shade.anchorMin = shade.anchorMax = shade.pivot = new Vector2(0.5f, 0.5f);
        shade.sizeDelta = new Vector2(1100f, 1100f);
        var si = sg.GetComponent<Image>(); si.sprite = shadeSprite; si.raycastTarget = false;

        if (burstSprite == null) burstSprite = MakeBurstSprite();
        var go = new GameObject("Burst", typeof(RectTransform), typeof(Image));
        burst = (RectTransform)go.transform;
        burst.SetParent(transform, false);
        burst.SetAsFirstSibling();                                        // behind the board
        shade.SetAsFirstSibling();                                        // dark spot behind the burst
        burst.anchorMin = burst.anchorMax = burst.pivot = new Vector2(0.5f, 0.5f);
        burst.sizeDelta = new Vector2(1000f, 1000f);
        if (characterImage != null)
        {
            // center the burst on the board
            Vector3 world = characterImage.rectTransform.TransformPoint(characterImage.rectTransform.rect.center);
            burst.localPosition = transform.InverseTransformPoint(world);
        }
        burstImage = go.GetComponent<Image>();
        burstImage.sprite = burstSprite; burstImage.raycastTarget = false;
    }

    TMP_Text hiddenStatus; float hiddenStatusAlpha = 1f;
    void RestoreStatus()
    {
        if (hiddenStatus != null) hiddenStatus.alpha = hiddenStatusAlpha;
        hiddenStatus = null;
    }

    void Update()
    {
        if (burst != null && canvasGroup != null && canvasGroup.alpha > 0f)
            burst.Rotate(0f, 0f, -35f * Time.unscaledDeltaTime);
    }

    void Awake()
    {
        Instance = this;

        // No dark see-through screen any more — the table stays visible and a color burst
        // spins behind the board instead (BuildBurst).
        Image bg = GetComponent<Image>();
        if (bg == null) bg = gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0f);
        bg.raycastTarget = false;

        // a little quicker so turns keep moving
        preDelay           = Mathf.Min(preDelay, 0.35f);
        holdAfterAnimation = Mathf.Min(holdAfterAnimation, 0.35f);
        fadeTime           = Mathf.Min(fadeTime, 0.2f);

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Hide via alpha — never deactivate the GameObject or Start/coroutines won't run
        canvasGroup.alpha          = 0f;
        canvasGroup.blocksRaycasts = false;

        // Pin the caption to the top of the panel, big and bold, so it's readable
        // and clear of the character in the middle.
        if (trickLabel != null)
        {
            RectTransform lrt = trickLabel.rectTransform;
            lrt.anchorMin = new Vector2(0.5f, 1f);
            lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.pivot     = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, -40f);
            lrt.sizeDelta        = new Vector2(800f, 160f);

            trickLabel.alignment          = TMPro.TextAlignmentOptions.Top;
            trickLabel.enableAutoSizing   = false;
            trickLabel.fontSize           = 96;
            trickLabel.fontStyle          = TMPro.FontStyles.Bold;
            trickLabel.color              = new Color(1f, 0.80f, 0.16f);   // gold
            trickLabel.textWrappingMode   = TextWrappingModes.NoWrap;
            trickLabel.outlineWidth       = 0.22f;
            trickLabel.outlineColor       = new Color32(20, 20, 30, 255);

            // smaller white line under the trick name: who did it
            subLabel = Instantiate(trickLabel, trickLabel.transform.parent);
            subLabel.name = "WhoLabel";
            subLabel.fontSize = 40;
            subLabel.color = Color.white;
            subLabel.rectTransform.anchoredPosition = new Vector2(0f, -175f);
            subLabel.rectTransform.sizeDelta = new Vector2(800f, 60f);
            subLabel.text = "";
        }

        BuildBurst();
        LoadAnimations();
    }

    void LoadAnimations()
    {
        var list = new List<TrickAnimEntry>();

        foreach (var kvp in FolderMap)
        {
            Sprite[] sprites = LoadFolderSprites(kvp.Value);

            if (sprites == null || sprites.Length == 0)
            {
                Debug.LogWarning("TrickAnimationUI: no sprites found for '" + kvp.Key +
                                 "' — expected a folder like Resources/SkaterAnimations/" + kvp.Value +
                                 " (check the PNGs are set to Texture Type: Sprite).");
                continue;
            }

            // Sort numerically by filename (_00, _01, _02 ...)
            System.Array.Sort(sprites, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

            list.Add(new TrickAnimEntry
            {
                trickName    = kvp.Key,
                folder       = kvp.Value,
                frames       = sprites,
                boardFrames  = LoadBoardSprites(kvp.Value),
                wheelsFrames = LoadWheelsSprites(kvp.Value),
                deckFrames   = LoadDeckDesignSprites(kvp.Value),
                fps          = 12,
            });
            Debug.Log("TrickAnimationUI: loaded " + sprites.Length + " frames for " + kvp.Key);
        }

        trickAnimations = list.ToArray();
    }

    // Loads a trick's board frames. The board IS the deck skin: if a non-default deck
    // is equipped, load its full-board variant first (SkaterAnimations/<style>/<trick>/),
    // else fall back to the default (SkaterAnimations/<trick>/). One coherent image per
    // deck — no overlay, so no double-image bleed.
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

    // Resources.LoadAll needs a near-exact path, so try common folder-name variants
    // (case + spacing + separators) — "kick flip", "Kick Flip", "kickflip", "kick_flip"...
    Sprite[] LoadAnimSubfolder(string sub)
    {
        const string dir = "SkaterAnimations/";
        string[] candidates =
        {
            sub,
            sub.ToLower(),
            CapitalizeWords(sub),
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

    // Deck DESIGN overlay disabled — the whole board swaps per deck instead (cleaner).
    Sprite[] LoadDeckDesignSprites(string trickFolder) => null;

    // ── Board / Wheels layer loaders ─────────────────────────────────────────
    // Board layer:  Resources/SkaterBoard/<trick>/             (default — no graphic)
    //               Resources/SkaterBoard/<style>/<trick>/     (deck graphic baked in)
    //   e.g. deck_neon_green → SkaterBoard/neon_green/ollie/
    // Wheels layer: Resources/SkaterWheels/<trick>/            (optional separate layer)
    // All optional — hidden automatically if no sprites found.

    Sprite[] LoadBoardSprites(string trickFolder)
    {
        // Deck style: strip "deck_" prefix to get the subfolder name
        ShopItem deck    = ShopInventory.GetEquipped(ShopCategory.Deck);
        string styleSlug = (deck != null && deck.id != "deck_natural")
            ? deck.id.Replace("deck_", "") + "/"
            : "";

        if (styleSlug.Length > 0)
        {
            Sprite[] s = TryBoardFolder("SkaterBoard/" + styleSlug + trickFolder);
            if (s != null) return s;
        }
        return TryBoardFolder("SkaterBoard/" + trickFolder);
    }

    Sprite[] LoadWheelsSprites(string trickFolder) =>
        TryBoardFolder("SkaterWheels/" + trickFolder);

    // Same tolerant variant search as LoadFolderSprites but for board paths.
    static Sprite[] TryBoardFolder(string path)
    {
        string[] variants =
        {
            path,
            path.ToLower(),
            path.Replace(" ", "_"),
            path.Replace(" ", "-"),
            path.Replace(" ", ""),
        };
        foreach (string v in variants)
        {
            Sprite[] s = Resources.LoadAll<Sprite>(v);
            if (s != null && s.Length > 0)
            {
                System.Array.Sort(s, (a, b) =>
                    string.Compare(a.name, b.name, System.StringComparison.Ordinal));
                return s;
            }
        }
        return null;
    }

    // "kick flip" -> "Kick Flip"
    static string CapitalizeWords(string s)
    {
        string[] parts = s.Split(' ');
        for (int i = 0; i < parts.Length; i++)
            if (parts[i].Length > 0)
                parts[i] = char.ToUpper(parts[i][0]) + parts[i].Substring(1);
        return string.Join(" ", parts);
    }

    public void PlayTrickAnimation(string trickName, string playerName)
    {
        TrickAnimEntry entry = FindEntry(trickName);
        if (entry == null || entry.frames == null || entry.frames.Length == 0) return;

        string label = playerName.ToUpper() + "\n" + entry.trickName.ToUpper() + "!";
        RestoreStatus();
        StopAllCoroutines();
        StartCoroutine(RunFrames(entry.frames, label, entry.fps, preDelay,
            entry.boardFrames, entry.wheelsFrames, entry.deckFrames));
    }

    /// <summary>
    /// Plays a one-off reaction animation by its Resources/SkaterAnimations folder name
    /// (e.g. "victory", "fall back", "hit obstacle"). For game events, not matchable tricks.
    /// </summary>
    public void PlayEvent(string folderName, string label, float pre = 0.1f)
    {
        Sprite[] frames = GetEventFrames(folderName);
        if (frames == null || frames.Length == 0) return;

        RestoreStatus();
        StopAllCoroutines();
        StartCoroutine(RunFrames(frames, label, 12, pre,
            LoadBoardSprites(folderName), LoadWheelsSprites(folderName),
            LoadDeckDesignSprites(folderName)));
    }

    // Load + cache an event folder's sprites the first time it's requested.
    Sprite[] GetEventFrames(string folderName)
    {
        if (eventCache.TryGetValue(folderName, out Sprite[] cached))
            return cached;

        Sprite[] frames = LoadFolderSprites(folderName);
        if (frames != null && frames.Length > 0)
            System.Array.Sort(frames, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

        eventCache[folderName] = frames;   // cache even if null so we don't rescan every time
        return frames;
    }

    TrickAnimEntry FindEntry(string trickName)
    {
        if (trickAnimations == null) return null;
        foreach (TrickAnimEntry e in trickAnimations)
            if (e.trickName == trickName) return e;
        return null;
    }

    IEnumerator RunFrames(Sprite[] frames, string label, int fps, float pre,
                          Sprite[] boardFrames = null, Sprite[] wheelsFrames = null,
                          Sprite[] deckFrames  = null)
    {
        IsPlaying = true;
        canvasGroup.blocksRaycasts = false;

        if (pre > 0f) yield return new WaitForSeconds(pre);

        // "RAD RHONDA\nKICKFLIP!" -> big gold "KICKFLIP!" with "RAD RHONDA" under it
        string who = "", what = label ?? "";
        int nl = what.IndexOf('\n');
        if (nl >= 0) { who = what.Substring(0, nl); what = what.Substring(nl + 1); }
        if (trickLabel != null) trickLabel.text = what;
        if (subLabel   != null) subLabel.text   = who;

        CenterBurst();

        // red burst for bad news (BLOCKED / MISSED), orange-gold for everything else
        bool bad = what.Contains("BLOCKED") || what.Contains("MISSED");
        if (burstImage != null) burstImage.color = bad ? new Color(1f, 0.35f, 0.35f) : Color.white;

        // the turn message would sit under the board — hide it until the popup is gone
        RestoreStatus();
        TMP_Text status = UIManager.Instance != null ? UIManager.Instance.statusText : null;
        if (status != null) { hiddenStatus = status; hiddenStatusAlpha = status.alpha; status.alpha = 0f; }

        // Fade in: burst grows, trick name slams down from big
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.18f;
            float k = Mathf.Clamp01(t);
            canvasGroup.alpha = k;
            float ease = 1f - (1f - k) * (1f - k);
            if (burst != null) burst.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, ease);
            if (shade != null) shade.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, ease);
            if (trickLabel != null) trickLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, ease);
            yield return null;
        }
        canvasGroup.alpha = 1f;
        if (trickLabel != null) trickLabel.rectTransform.localScale = Vector3.one;

        // Render order: board layers (back) < character < deck design (front, on top of the deck)
        if (characterImage  != null) characterImage.transform.SetAsLastSibling();
        if (deckDesignImage != null) deckDesignImage.transform.SetAsLastSibling();

        // Apply shop tints to all layers
        if (characterImage != null)
        {
            ShopItem skin = ShopInventory.GetEquipped(ShopCategory.Skater);
            characterImage.color = skin != null ? skin.previewColor : Color.white;
        }
        if (boardOverlayImage != null)
        {
            boardOverlayImage.color   = Color.white;
            boardOverlayImage.enabled = boardFrames != null && boardFrames.Length > 0;
        }
        if (wheelsOverlayImage != null)
        {
            ShopItem wheels = ShopInventory.GetEquipped(ShopCategory.Wheels);
            wheelsOverlayImage.color   = wheels != null ? wheels.previewColor : Color.white;
            wheelsOverlayImage.enabled = wheelsFrames != null && wheelsFrames.Length > 0;
        }
        // Deck DESIGN overlay — the player's equipped graphic, true-color, on top of the deck
        if (deckDesignImage != null)
        {
            deckDesignImage.color   = Color.white;
            deckDesignImage.enabled = deckFrames != null && deckFrames.Length > 0;
        }

        // Play frames — all layers in sync
        float frameDuration = 1f / Mathf.Max(1, fps);
        int fi = 0;
        foreach (Sprite frame in frames)
        {
            if (characterImage != null) characterImage.sprite = frame;
            if (boardOverlayImage  != null && boardFrames  != null && fi < boardFrames.Length)
                boardOverlayImage.sprite  = boardFrames[fi];
            if (wheelsOverlayImage != null && wheelsFrames != null && fi < wheelsFrames.Length)
                wheelsOverlayImage.sprite = wheelsFrames[fi];
            if (deckDesignImage    != null && deckFrames   != null && fi < deckFrames.Length)
                deckDesignImage.sprite    = deckFrames[fi];
            fi++;
            yield return new WaitForSeconds(frameDuration);
        }

        yield return new WaitForSeconds(holdAfterAnimation);

        // Fade out
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        RestoreStatus();
        IsPlaying = false;
    }
}
