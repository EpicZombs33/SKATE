using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CardArtEntry
{
    public string cardName;
    public Sprite art;
}

/// <summary>
/// Maps card names to their artwork sprites.
///
/// THREE WAYS TO SUPPLY ART (priority order: manual > CardArt folder > animation frame):
///
///   A) AUTO-LOAD from animation frames (zero work — enabled by default)
///      Uses a middle frame from the existing SkaterAnimations folders as card art.
///      Same images the trick animation plays — no extra files needed.
///
///   B) CardArt folder override
///      1. Create  Assets/Resources/CardArt/
///      2. Drop PNGs named after the card: Ollie.png  Kickflip.png  Cone.png …
///      3. Set Texture Type = Sprite → Apply.
///      These beat the animation-frame fallback for the same card name.
///
///   C) Manual Inspector overrides
///      Fill in the "entries" list. These beat everything.
///
/// If a card has no sprite from any source, CardDisplay shows its text fallback.
/// </summary>
public class CardArtLibrary : MonoBehaviour
{
    public static CardArtLibrary Instance;

    [Header("Manual overrides (optional — beats everything else)")]
    public List<CardArtEntry> entries = new List<CardArtEntry>();

    [Header("CardArt folder (optional)")]
    [Tooltip("Auto-load sprites from Resources/CardArt/ by file name.")]
    public bool autoLoadFromResources = true;
    public string resourceFolder = "CardArt";

    [Header("Animation frame fallback")]
    [Tooltip("Use a frame from the trick animation as the card image. Zero extra work.")]
    public bool useAnimationFrameAsFallback = true;
    [Tooltip("Which frame to use (0 = first). Middle of the animation usually looks best.")]
    public int animationFrameIndex = 5;

    // card name → animation subfolder (mirrors TrickAnimationUI.FolderMap)
    static readonly Dictionary<string, string> AnimFolderMap = new Dictionary<string, string>
    {
        { "Ollie",        "ollie"       },
        { "Kickflip",     "kick flip"   },
        { "Heelflip",     "heel flip"   },
        { "Pop-Shove-It", "pop shove it" },  // folder is pop_shove_it — underscore variant is tried automatically
        { "Impossible",   "impossible"  },
        { "50-50 Grind",  "50-50 grind" },
        { "5-0 Grind",    "5-0 grind"   },
        { "Noseslide",    "noseslide"   },
        { "Nosegrind",    "nosegrind"   },
        { "Tail Grab",    "tail grab"   },
    };

    readonly Dictionary<string, Sprite> lookup = new Dictionary<string, Sprite>();

    void Awake()
    {
        Instance = this;
        Build();
    }

    void Build()
    {
        lookup.Clear();

        // 1) Animation frame fallback — lowest priority, loaded first so it can be overridden
        if (useAnimationFrameAsFallback)
        {
            foreach (var kvp in AnimFolderMap)
            {
                Sprite[] frames = LoadFolderSprites(kvp.Value);
                if (frames == null || frames.Length == 0) continue;
                System.Array.Sort(frames, (a, b) =>
                    string.Compare(a.name, b.name, System.StringComparison.Ordinal));
                int idx = Mathf.Clamp(animationFrameIndex, 0, frames.Length - 1);
                lookup[kvp.Key] = frames[idx];
            }
            Debug.Log("CardArtLibrary: loaded " + lookup.Count + " art(s) from animation frames.");
        }

        // 2) CardArt folder sprites override animation frames
        if (autoLoadFromResources)
        {
            Sprite[] loaded = Resources.LoadAll<Sprite>(resourceFolder);
            foreach (Sprite s in loaded)
                if (s != null) lookup[s.name] = s;
            Debug.Log("CardArtLibrary: auto-loaded " + loaded.Length +
                      " sprite(s) from Resources/" + resourceFolder);
        }

        // 3) Manual Inspector entries override everything
        foreach (CardArtEntry e in entries)
            if (e != null && !string.IsNullOrEmpty(e.cardName) && e.art != null)
                lookup[e.cardName] = e.art;
    }

    // Try multiple casing/spacing variants — mirrors TrickAnimationUI.LoadFolderSprites
    Sprite[] LoadFolderSprites(string folder)
    {
        const string dir = "SkaterAnimations/";
        string[] candidates =
        {
            folder,
            folder.ToLower(),
            folder.Replace(" ", ""),
            folder.ToLower().Replace(" ", ""),
            folder.Replace(" ", "_"),
        };
        foreach (string c in candidates)
        {
            Sprite[] s = Resources.LoadAll<Sprite>(dir + c);
            if (s != null && s.Length > 0) return s;
        }
        return null;
    }

    public Sprite GetArt(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return null;
        return lookup.TryGetValue(cardName, out Sprite s) ? s : null;
    }
}
