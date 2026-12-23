using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pixel skater animations. Every skater (one per avatar) has the same set of sheets in
/// Resources/PixelSkaters/&lt;avatar&gt;/: &lt;anim&gt;.png is one row of 80x88 frames, and
/// &lt;anim&gt;_deckmap.png / _wheels.png / _trucks.png line up with it frame for frame.
///
/// The deck map says, for every board pixel, which spot of the deck it shows (R = tail to nose,
/// G = across, B = which face + light level). We paint the equipped deck picture
/// (Resources/PixelSkaters/decks/&lt;deck id&gt;.png, a flat top-down picture, tail on the left)
/// through it, and tint the wheels/trucks masks with the equipped colors. Built once, then cached.
/// </summary>
public static class PixelSkaterAnims
{
    public const int FrameW = 80, FrameH = 88;
    public const int Fps = 24;
    const string Root = "PixelSkaters/";

    // card / event name -> sheet name
    static readonly Dictionary<string, string> Files = new Dictionary<string, string>
    {
        { "Ollie", "ollie" }, { "Kickflip", "kickflip" }, { "Heelflip", "heelflip" },
        { "Pop-Shove-It", "popshoveit" }, { "Impossible", "impossible" },
        { "50-50 Grind", "5050grind" }, { "5-0 Grind", "50grind" },
        { "Noseslide", "noseslide" }, { "Nosegrind", "nosegrind" }, { "Tail Grab", "tailgrab" },
        { "victory", "victory" }, { "lose", "lose" },
        { "fall back", "fall_back" }, { "fall front", "fall_front" }, { "hit obstacle", "hit_obstacle" },
        { "land", "land" }, { "nollie", "nollie" }, { "No comply", "no_comply" },
        { "indy grab", "indy_grab" }, { "nose manual", "nose_manual" },
        { "idle", "idle" }, { "roll", "roll" }, { "push", "push" },
        { "Varial Flip", "varialflip" }, { "360 Flip", "360flip" }, { "Hardflip", "hardflip" },
        { "Boardslide", "boardslide" }, { "Smith Grind", "smithgrind" },
    };

    // each AI skater rides their own deck (the human rides whatever they equipped)
    static readonly Dictionary<string, string> SignatureDeck = new Dictionary<string, string>
    {
        { "snapback", "deck_blaze" }, { "mohawk", "deck_toxic" }, { "bandana", "deck_shadow" },
        { "headphones", "deck_tide" }, { "afro", "deck_sunset" }, { "beanie", "deck_tiger" },
        { "helmet", "deck_galaxy" }, { "bandanagirl", "deck_cherry" }, { "juicy", "deck_graffiti" },
    };

    // Skater tab = shirt color. Recolors the top (shirt / hoodie / jacket) through <anim>_top.png.
    static readonly Dictionary<string, Color32> Outfit = new Dictionary<string, Color32>
    {
        { "skater_red",    new Color32(220, 50, 60, 255) },
        { "skater_blue",   new Color32(60, 110, 220, 255) },
        { "skater_green",  new Color32(60, 180, 90, 255) },
        { "skater_shadow", new Color32(50, 52, 64, 255) },
        { "skater_gold",   new Color32(240, 190, 50, 255) },
        { "skater_orange", new Color32(240, 130, 40, 255) },
        { "skater_pink",   new Color32(240, 110, 170, 255) },
        { "skater_teal",   new Color32(40, 170, 170, 255) },
        { "skater_purple", new Color32(140, 80, 210, 255) },
        { "skater_white",  new Color32(180, 182, 190, 255) },   // x1.4 light level -> near white
    };

    // Hats tab: anything but the default swaps the base sheet for <anim>_nohat and (except "No Hat")
    // lays Resources/PixelSkaters/hats/<hat id>/<anim>.png on top. Hat layers line up with every skater.
    const string DefaultHat = "hat_default", NoHat = "hat_none";

    /// <summary>Shop preview of this avatar in this outfit (Resources/PixelSkaters/previews/&lt;avatar&gt;_&lt;item id&gt;).</summary>
    public static Sprite Preview(int avatar, ShopItem item)
    {
        if (item == null || avatar < 0 || avatar >= AINames.Avatars.Length) return null;
        return Resources.Load<Sprite>(Root + "previews/" + AINames.Avatars[avatar] + "_" + item.id);
    }

    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
    static readonly List<Texture2D> built = new List<Texture2D>();
    static string cacheSig;

    public static bool Has(string anim) => anim != null && Files.ContainsKey(anim);

    // frame where the tail snaps (the pop sound goes here)
    static readonly Dictionary<string, int> Pop = new Dictionary<string, int>
    {
        { "ollie", 8 }, { "tailgrab", 8 }, { "kickflip", 6 }, { "heelflip", 6 }, { "popshoveit", 6 },
        { "impossible", 6 }, { "5050grind", 6 }, { "50grind", 6 }, { "nosegrind", 6 }, { "noseslide", 6 },
        { "nollie", 6 }, { "no_comply", 4 }, { "indy_grab", 6 }, { "nose_manual", 3 },
        { "varialflip", 6 }, { "360flip", 6 }, { "hardflip", 6 }, { "boardslide", 6 }, { "smithgrind", 6 },
    };

    /// <summary>Frame the board pops on for this trick/event, or -1.</summary>
    public static int PopFrame(string anim) =>
        anim != null && Files.TryGetValue(anim, out string f) && Pop.TryGetValue(f, out int k) ? k : -1;

    /// <summary>Frames for this avatar doing this trick/event, or null if there are none (caller falls back).</summary>
    public static Sprite[] Get(int avatar, string anim, bool isHuman)
    {
        if (avatar < 0 || avatar >= AINames.Avatars.Length) return null;
        if (anim == null || !Files.TryGetValue(anim, out string file)) return null;
        string skater = AINames.Avatars[avatar];

        ShopItem deck   = isHuman ? ShopInventory.GetEquipped(ShopCategory.Deck)   : null;
        ShopItem wheels = isHuman ? ShopInventory.GetEquipped(ShopCategory.Wheels) : null;
        ShopItem trucks = isHuman ? ShopInventory.GetEquipped(ShopCategory.Trucks) : null;
        ShopItem outfit = isHuman ? ShopInventory.GetEquipped(ShopCategory.Skater) : null;
        ShopItem hatIt  = isHuman ? ShopInventory.GetEquipped(ShopCategory.Hat)    : null;
        string hat = hatIt != null ? hatIt.id : DefaultHat;
        bool hasShirt = outfit != null && Outfit.ContainsKey(outfit.id);
        Color32 shirt = hasShirt ? Outfit[outfit.id] : new Color32(0, 0, 0, 0);
        string deckId = deck != null ? deck.id
                      : (!isHuman && SignatureDeck.TryGetValue(skater, out string sd) ? sd : "deck_classic");

        // gear changed in the shop -> rebuild everything. Always YOUR gear, whoever is being drawn:
        // reading "no gear" for AI skaters made every human/AI switch look like a change and destroyed
        // textures that cards and animations were still showing (white / garbled card art).
        string sig = GearSig();
        if (sig != cacheSig) { Clear(); cacheSig = sig; }

        string key = skater + "/" + file + "/" + (isHuman ? "you" : deckId);
        if (cache.TryGetValue(key, out Sprite[] s)) return s;
        s = Build(skater, file, deckId, Tint(wheels, ShopCategory.Wheels), Tint(trucks, ShopCategory.Trucks), hasShirt, shirt, hat);
        cache[key] = s;
        return s;
    }

    static string GearSig()
    {
        ShopItem d = ShopInventory.GetEquipped(ShopCategory.Deck), w = ShopInventory.GetEquipped(ShopCategory.Wheels),
                 t = ShopInventory.GetEquipped(ShopCategory.Trucks), o = ShopInventory.GetEquipped(ShopCategory.Skater),
                 h = ShopInventory.GetEquipped(ShopCategory.Hat);
        return (d != null ? d.id : "-") + "|" + (w != null ? w.id : "-") + "|" + (t != null ? t.id : "-") + "|" +
               (o != null ? o.id : "-") + "|" + (h != null ? h.id : DefaultHat);
    }

    // equipped color, or the free default's color when nothing is equipped
    static Color32 Tint(ShopItem item, ShopCategory cat)
    {
        if (item == null)
            foreach (ShopItem it in ShopCatalog.All)
                if (it.category == cat && it.price == 0) { item = it; break; }
        Color c = item != null ? item.previewColor : Color.white;
        return (Color32)c;
    }

    public static void Clear()
    {
        foreach (Texture2D t in built) if (t != null) Object.Destroy(t);
        built.Clear();
        cache.Clear();
    }

    static Sprite[] Build(string skater, string file, string deckId, Color32 wheelCol, Color32 truckCol, bool hasShirt, Color32 shirt, string hat = DefaultHat)
    {
        string dir = Root + skater + "/";
        bool swapHat = hat != DefaultHat;
        Texture2D baseT = swapHat ? Resources.Load<Texture2D>(dir + file + "_nohat") : null;
        if (baseT == null) { baseT = Resources.Load<Texture2D>(dir + file); swapHat = false; }   // no hatless sheet -> keep own look
        Texture2D hatT = swapHat && hat != NoHat ? Resources.Load<Texture2D>(Root + "hats/" + hat + "/" + file) : null;
        if (baseT == null) return null;
        if (!baseT.isReadable) { Debug.LogWarning("PixelSkaterAnims: " + dir + file + " needs Read/Write enabled."); return null; }
        Texture2D mapT = Resources.Load<Texture2D>(dir + file + "_deckmap");
        Texture2D whT  = Resources.Load<Texture2D>(dir + file + "_wheels");
        Texture2D trT  = Resources.Load<Texture2D>(dir + file + "_trucks");
        Texture2D topT = hasShirt ? Resources.Load<Texture2D>(dir + file + "_top") : null;
        Texture2D art  = Resources.Load<Texture2D>(Root + "decks/" + deckId);
        if (art == null || !art.isReadable) art = Resources.Load<Texture2D>(Root + "decks/deck_classic");

        int w = baseT.width, h = baseT.height;
        Color32[] px = baseT.GetPixels32();
        Color32[] dm = Readable(mapT, w, h) ? mapT.GetPixels32() : null;
        Color32[] wm = Readable(whT, w, h)  ? whT.GetPixels32()  : null;
        Color32[] tm = Readable(trT, w, h)  ? trT.GetPixels32()  : null;
        Color32[] sm = Readable(topT, w, h) ? topT.GetPixels32() : null;
        Color32[] hm = Readable(hatT, w, h) ? hatT.GetPixels32() : null;
        Color32[] ap = art != null && art.isReadable ? art.GetPixels32() : null;
        int aw = art != null ? art.width : 1, ah = art != null ? art.height : 1;

        Color32 grip = new Color32(40, 40, 50, 255), grip2 = new Color32(64, 64, 78, 255), ply = new Color32(222, 190, 140, 255);
        for (int i = 0; i < px.Length; i++)
        {
            if (dm != null && dm[i].a > 0)
            {
                byte b = dm[i].b;
                int face = b >= 224 ? 2 : (b >= 128 ? 1 : 0);          // 2 bottom graphic, 1 grip, 0 edge
                int baseB = face == 2 ? 224 : (face == 1 ? 128 : 64);
                int lvl = Mathf.Clamp((b - baseB) / 8, 0, 2);
                float f = lvl == 0 ? 0.74f : (lvl == 1 ? 0.9f : 1.06f);
                Color32 c;
                if (face == 2 && ap != null)
                {
                    int ax = Mathf.Clamp(dm[i].r * aw / 256, 0, aw - 1);
                    int ay = Mathf.Clamp(ah - 1 - dm[i].g * ah / 256, 0, ah - 1);   // texture rows run bottom-up
                    c = ap[ay * aw + ax];
                }
                else if (face == 1)
                {
                    int x = i % w, y = i / w;
                    c = ((x + y) % 7 != 0) ? grip : grip2;
                }
                else c = ply;
                px[i] = Scale(c, f);
            }
            if (sm != null && sm[i].a > 0) px[i] = Scale(shirt, sm[i].r / 255f * 1.4f);
            if (wm != null && wm[i].a > 0) px[i] = Scale(wheelCol, wm[i].r / 255f * 1.1f);
            if (tm != null && tm[i].a > 0) px[i] = Scale(truckCol, tm[i].r / 255f * 1.1f);
            if (hm != null && hm[i].a > 0) px[i] = hm[i];
        }

        // the source sheets are only needed for their pixels — free them (they're Read/Write, so they'd
        // otherwise sit in memory twice for the rest of the session)
        foreach (Texture2D src in new[] { baseT, mapT, whT, trT, topT, hatT })
            if (src != null) Resources.UnloadAsset(src);

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(px);
        tex.Apply(false, true);                   // upload, then drop the CPU copy
        built.Add(tex);

        int n = w / FrameW;
        var sprites = new Sprite[n];
        for (int k = 0; k < n; k++)
            sprites[k] = Sprite.Create(tex, new Rect(k * FrameW, 0, FrameW, FrameH), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        return sprites;
    }

    static bool Readable(Texture2D t, int w, int h) => t != null && t.isReadable && t.width == w && t.height == h;

    static Color32 Scale(Color32 c, float f) =>
        new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), 255);
}
