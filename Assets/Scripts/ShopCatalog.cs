using UnityEngine;

public enum ShopCategory { CardBack, TableTheme, CardTheme, TrackerSkin, PowerUp, Skater, Deck, Trucks, Wheels, Hat, Bundle }

/// <summary>
/// One purchasable item. The first item listed in each category is the FREE default
/// (price 0) — it's always owned and equipped until the player buys + equips another.
/// previewColor is the swatch shown in the shop (and, in Layer 3, the actual color applied).
/// </summary>
public class ShopItem
{
    public readonly string id;
    public readonly string displayName;
    public readonly ShopCategory category;
    public readonly int price;
    public readonly Color previewColor;
    public readonly bool consumable;   // power-ups: bought as a stash count, used up in-game

    public ShopItem(string id, string displayName, ShopCategory category, int price, Color previewColor, bool consumable = false)
    {
        this.id = id;
        this.displayName = displayName;
        this.category = category;
        this.price = price;
        this.previewColor = previewColor;
        this.consumable = consumable;
    }
}

/// <summary>
/// The full shop catalog — single source of truth for the shop screen and the
/// cosmetic appliers (Layer 3). Add items here and they show up automatically.
/// </summary>
public static class ShopCatalog
{
    public static readonly ShopItem[] All =
    {
        // ── Card backs (face-down draw/discard cards) ──
        new ShopItem("back_classic", "Classic",  ShopCategory.CardBack, 0,    new Color(0.18f, 0.22f, 0.32f)),
        new ShopItem("back_grid",    "Grid",     ShopCategory.CardBack, 250,  new Color(0.20f, 0.50f, 0.80f)),
        new ShopItem("back_camo",    "Camo",     ShopCategory.CardBack, 400,  new Color(0.32f, 0.40f, 0.22f)),
        new ShopItem("back_neon",    "Neon",     ShopCategory.CardBack, 650,  new Color(0.10f, 0.90f, 0.80f)),
        new ShopItem("back_skull",   "Skull",    ShopCategory.CardBack, 900,  new Color(0.55f, 0.12f, 0.16f)),
        new ShopItem("back_gold",    "Gold",     ShopCategory.CardBack, 1300, new Color(0.85f, 0.65f, 0.15f)),
        new ShopItem("back_checker",   "Checker",   ShopCategory.CardBack, 300,  new Color(0.95f, 0.95f, 0.95f)),
        new ShopItem("back_wave",      "Wave",      ShopCategory.CardBack, 450,  new Color(0.15f, 0.45f, 0.75f)),
        new ShopItem("back_flames",    "Flames",    ShopCategory.CardBack, 600,  new Color(0.90f, 0.35f, 0.12f)),
        new ShopItem("back_lightning", "Lightning", ShopCategory.CardBack, 800,  new Color(1.00f, 0.85f, 0.25f)),
        new ShopItem("back_galaxy",    "Galaxy",    ShopCategory.CardBack, 1100, new Color(0.45f, 0.25f, 0.75f)),
        new ShopItem("back_holiday",   "Christmas", ShopCategory.CardBack, 5000, new Color(0.13f, 0.45f, 0.27f)),   // Christmas bundle (holiday event)
        new ShopItem("back_og_tester", "OG Tester", ShopCategory.CardBack, 5000, new Color(0.95f, 0.78f, 0.25f)),   // testers only (see IsExclusive)

        // ── Table / background themes ──
        new ShopItem("table_wood",     "Wood Ramp",    ShopCategory.TableTheme, 0,    new Color(0.59f, 0.40f, 0.21f)),   // default (first listed)
        new ShopItem("table_midnight", "Midnight",     ShopCategory.TableTheme, 0,    new Color(0.05f, 0.06f, 0.10f)),
        new ShopItem("table_street",   "Street",       ShopCategory.TableTheme, 250,  new Color(0.14f, 0.14f, 0.15f)),
        new ShopItem("table_concrete", "Skatepark",    ShopCategory.TableTheme, 300,  new Color(0.24f, 0.25f, 0.29f)),
        new ShopItem("table_garage",   "Garage",       ShopCategory.TableTheme, 400,  new Color(0.29f, 0.31f, 0.34f)),
        new ShopItem("table_brick",    "Brick Wall",   ShopCategory.TableTheme, 500,  new Color(0.35f, 0.18f, 0.16f)),
        new ShopItem("table_stickers", "Sticker Bomb", ShopCategory.TableTheme, 600,  new Color(0.11f, 0.11f, 0.13f)),
        new ShopItem("table_sunset",   "Sunset",       ShopCategory.TableTheme, 650,  new Color(0.45f, 0.18f, 0.25f)),
        new ShopItem("table_pool",     "Empty Pool",   ShopCategory.TableTheme, 900,  new Color(0.16f, 0.50f, 0.58f)),
        new ShopItem("table_vapor",    "Vapor",        ShopCategory.TableTheme, 1050, new Color(0.25f, 0.10f, 0.35f)),
        new ShopItem("table_rooftop",  "Rooftop",      ShopCategory.TableTheme, 1200, new Color(0.10f, 0.08f, 0.18f)),
        new ShopItem("table_snow",      "Snow Park",    ShopCategory.TableTheme, 700,  new Color(0.59f, 0.67f, 0.80f)),
        new ShopItem("table_boardwalk", "Boardwalk",    ShopCategory.TableTheme, 750,  new Color(0.66f, 0.44f, 0.27f)),
        new ShopItem("table_desert",    "Desert Ditch", ShopCategory.TableTheme, 800,  new Color(0.62f, 0.56f, 0.48f)),
        new ShopItem("table_holiday",   "Holiday",      ShopCategory.TableTheme, 650,  new Color(0.15f, 0.20f, 0.40f)),
        new ShopItem("table_schoolyard", "School Yard", ShopCategory.TableTheme, 450, new Color(0.30f, 0.33f, 0.34f)),
        new ShopItem("table_plaza", "Downtown Plaza", ShopCategory.TableTheme, 550, new Color(0.56f, 0.60f, 0.64f)),
        new ShopItem("table_autumn", "Autumn Park", ShopCategory.TableTheme, 700, new Color(0.81f, 0.77f, 0.53f)),
        new ShopItem("table_trainyard", "Train Yard", ShopCategory.TableTheme, 850, new Color(0.67f, 0.62f, 0.55f)),
        new ShopItem("table_rainy", "Rainy Street", ShopCategory.TableTheme, 950, new Color(0.09f, 0.14f, 0.20f)),
        new ShopItem("table_neon", "Neon Arcade", ShopCategory.TableTheme, 1100, new Color(0.13f, 0.02f, 0.24f)),

        // ── Card front color themes (first = current card background, #111827) ──
        new ShopItem("card_classic", "Classic", ShopCategory.CardTheme, 0,    new Color(0.067f, 0.094f, 0.153f)),
        new ShopItem("card_mono",    "Mono",    ShopCategory.CardTheme, 400,  new Color(0.16f, 0.16f, 0.16f)),
        new ShopItem("card_gold",    "Gold",    ShopCategory.CardTheme, 900,  new Color(0.22f, 0.17f, 0.04f)),
        new ShopItem("card_neon",    "Neon",    ShopCategory.CardTheme, 1300, new Color(0.16f, 0.04f, 0.22f)),

        // ── Letter-tracker skins (first = current red look) ──
        new ShopItem("track_classic", "Classic", ShopCategory.TrackerSkin, 0,   new Color(1.00f, 0.25f, 0.25f)),
        new ShopItem("track_mono",    "Mono",    ShopCategory.TrackerSkin, 250, new Color(0.95f, 0.95f, 0.95f)),
        new ShopItem("track_ice",     "Ice",     ShopCategory.TrackerSkin, 500, new Color(0.40f, 0.70f, 0.95f)),
        new ShopItem("track_gold",    "Gold",    ShopCategory.TrackerSkin, 900, new Color(0.95f, 0.78f, 0.20f)),

        // ── Power-ups (consumable — bought as a stash, used in-game) ──
        new ShopItem("pu_draw",   "Extra Draw",    ShopCategory.PowerUp, 80,  new Color(0.20f, 0.60f, 0.30f), consumable: true),
        new ShopItem("pu_peek",   "Peek",          ShopCategory.PowerUp, 110, new Color(0.45f, 0.25f, 0.70f), consumable: true),
        new ShopItem("pu_reroll", "Hand Reroll",   ShopCategory.PowerUp, 140, new Color(0.15f, 0.55f, 0.55f), consumable: true),
        new ShopItem("pu_hand",   "Big Hand",      ShopCategory.PowerUp, 150, new Color(0.85f, 0.63f, 0.12f), consumable: true),
        new ShopItem("pu_skip",   "Skip Turn",     ShopCategory.PowerUp, 170, new Color(0.70f, 0.25f, 0.20f), consumable: true),
        new ShopItem("pu_shield", "Letter Shield", ShopCategory.PowerUp, 200, new Color(0.25f, 0.45f, 0.80f), consumable: true),
        new ShopItem("pu_wax",    "Board Wax",     ShopCategory.PowerUp, 120, new Color(0.90f, 0.62f, 0.16f), consumable: true),

        // ── Skater recolors (tints the skater in idle + trick animations) ──
        new ShopItem("skater_default", "Default", ShopCategory.Skater, 0,    new Color(1.00f, 1.00f, 1.00f)),
        new ShopItem("skater_red",     "Red",     ShopCategory.Skater, 400,  new Color(1.00f, 0.50f, 0.50f)),
        new ShopItem("skater_blue",    "Blue",    ShopCategory.Skater, 400,  new Color(0.55f, 0.70f, 1.00f)),
        new ShopItem("skater_green",   "Green",   ShopCategory.Skater, 550,  new Color(0.55f, 1.00f, 0.60f)),
        new ShopItem("skater_shadow",  "Shadow",  ShopCategory.Skater, 900,  new Color(0.45f, 0.45f, 0.55f)),
        new ShopItem("skater_gold",    "Gold",    ShopCategory.Skater, 1300, new Color(1.00f, 0.85f, 0.40f)),
        new ShopItem("skater_orange",  "Orange",  ShopCategory.Skater, 450,  new Color(0.94f, 0.51f, 0.16f)),
        new ShopItem("skater_pink",    "Pink",    ShopCategory.Skater, 450,  new Color(0.94f, 0.43f, 0.67f)),
        new ShopItem("skater_teal",    "Teal",    ShopCategory.Skater, 550,  new Color(0.16f, 0.67f, 0.67f)),
        new ShopItem("skater_purple",  "Purple",  ShopCategory.Skater, 650,  new Color(0.55f, 0.31f, 0.82f)),
        new ShopItem("skater_white",   "White",   ShopCategory.Skater, 650,  new Color(0.93f, 0.93f, 0.94f)),

        // ── Hats (drawn on your pixel skater; Default = your skater's own look) ──
        new ShopItem("hat_default",      "Default",       ShopCategory.Hat, 0,    new Color(1.00f, 1.00f, 1.00f)),
        new ShopItem("hat_none",         "No Hat",        ShopCategory.Hat, 100,  new Color(0.60f, 0.60f, 0.60f)),
        new ShopItem("hat_beanie_red",    "Red Beanie",    ShopCategory.Hat, 300,  new Color(0.84f, 0.17f, 0.22f)),
        new ShopItem("hat_beanie_orange", "Orange Beanie", ShopCategory.Hat, 300,  new Color(0.94f, 0.51f, 0.16f)),
        new ShopItem("hat_cap_green",     "Green Cap",     ShopCategory.Hat, 350,  new Color(0.24f, 0.69f, 0.35f)),
        new ShopItem("hat_cap_back",      "Backwards Cap", ShopCategory.Hat, 450,  new Color(0.24f, 0.47f, 0.86f)),
        new ShopItem("bundle_xmas",       "Christmas Bundle", ShopCategory.Bundle, 2500, new Color(0.80f, 0.14f, 0.20f)),   // see ShopBundles
        new ShopItem("hat_santa",         "Santa Hat",     ShopCategory.Hat, 5000, new Color(0.84f, 0.14f, 0.19f)),   // Christmas bundle

        // ── Deck skins (full-board sprite swap; art goes in Resources/SkaterAnimations/<id>/<trick>/) ──
        // Classic is the free default — uses the base SkaterAnimations/<trick>/ folder.
        new ShopItem("deck_classic",  "Classic",  ShopCategory.Deck, 0,    new Color(0.82f, 0.65f, 0.38f)),
        new ShopItem("deck_galaxy",   "Galaxy",   ShopCategory.Deck, 600,  new Color(0.12f, 0.08f, 0.25f)),
        new ShopItem("deck_graffiti", "Graffiti", ShopCategory.Deck, 500,  new Color(0.90f, 0.25f, 0.55f)),
        new ShopItem("deck_blaze",    "Blaze",    ShopCategory.Deck, 500,  new Color(0.85f, 0.35f, 0.05f)),
        new ShopItem("deck_bloom",    "Bloom",    ShopCategory.Deck, 400,  new Color(0.25f, 0.85f, 0.75f)),
        new ShopItem("deck_neon_green", "Neon",     ShopCategory.Deck, 700,  new Color(0.05f, 0.85f, 0.95f)),
        new ShopItem("deck_gold",     "Gold",     ShopCategory.Deck, 1300, new Color(0.90f, 0.75f, 0.18f)),
        new ShopItem("deck_camo",     "Camo",     ShopCategory.Deck, 500,  new Color(0.35f, 0.42f, 0.20f)),
        new ShopItem("deck_tide",     "Tide",     ShopCategory.Deck, 600,  new Color(0.25f, 0.55f, 0.85f)),
        new ShopItem("deck_lava",     "Lava",     ShopCategory.Deck, 700,  new Color(0.75f, 0.20f, 0.05f)),
        new ShopItem("deck_candy",    "Candy",    ShopCategory.Deck, 500,  new Color(0.95f, 0.55f, 0.70f)),
        new ShopItem("deck_tiger",    "Tiger",    ShopCategory.Deck, 700,  new Color(0.90f, 0.55f, 0.10f)),
        new ShopItem("deck_circuit",  "Circuit",  ShopCategory.Deck, 800,  new Color(0.15f, 0.75f, 0.35f)),
        new ShopItem("deck_frost",    "Frost",    ShopCategory.Deck, 600,  new Color(0.75f, 0.90f, 1.00f)),
        new ShopItem("deck_sunset",   "Sunset",   ShopCategory.Deck, 500,  new Color(0.95f, 0.60f, 0.45f)),
        new ShopItem("deck_toxic",    "Toxic",    ShopCategory.Deck, 700,  new Color(0.25f, 0.85f, 0.20f)),
        new ShopItem("deck_royal",    "Royal",    ShopCategory.Deck, 900,  new Color(0.40f, 0.15f, 0.75f)),
        new ShopItem("deck_cherry",   "Cherry",   ShopCategory.Deck, 600,  new Color(0.75f, 0.10f, 0.15f)),
        new ShopItem("deck_shadow",   "Shadow",   ShopCategory.Deck, 800,  new Color(0.35f, 0.35f, 0.40f)),
        new ShopItem("deck_holiday",  "Gingerbread", ShopCategory.Deck, 5000, new Color(0.59f, 0.36f, 0.19f)),   // Christmas bundle (holiday event)
        // Christmas decks: in the shop only until the holiday event ends (see IsSeasonOver)
        new ShopItem("deck_xmas_candy",   "Candy Cane",   ShopCategory.Deck, 600, new Color(0.84f, 0.14f, 0.19f)),
        new ShopItem("deck_xmas_present", "Present",      ShopCategory.Deck, 600, new Color(0.11f, 0.47f, 0.25f)),
        new ShopItem("deck_xmas_sweater", "Ugly Sweater", ShopCategory.Deck, 650, new Color(0.84f, 0.14f, 0.19f)),
        new ShopItem("deck_xmas_lights",  "Xmas Lights",  ShopCategory.Deck, 700, new Color(0.11f, 0.43f, 0.25f)),
        new ShopItem("deck_xmas_night",   "Snowy Night",  ShopCategory.Deck, 700, new Color(0.09f, 0.13f, 0.28f)),

        // ── Trucks color (tints the board overlay layer) ──
        new ShopItem("trucks_silver", "Classic", ShopCategory.Trucks, 0,  new Color(0.27f, 0.47f, 0.69f)),   // free default = the original blue trucks
        new ShopItem("trucks_chrome", "Silver", ShopCategory.Trucks, 200, new Color(0.88f, 0.88f, 0.92f)),
        new ShopItem("trucks_black",  "Black",  ShopCategory.Trucks, 300, new Color(0.18f, 0.18f, 0.20f)),
        new ShopItem("trucks_xmas",   "Candy Cane", ShopCategory.Trucks, 5000, new Color(0.86f, 0.16f, 0.22f)),   // Christmas bundle
        new ShopItem("trucks_gold",   "Gold",   ShopCategory.Trucks, 500, new Color(0.88f, 0.68f, 0.15f)),
        new ShopItem("trucks_teal",   "Teal",   ShopCategory.Trucks, 700, new Color(0.18f, 0.65f, 0.65f)),
        new ShopItem("trucks_red",    "Red",    ShopCategory.Trucks, 900, new Color(0.78f, 0.15f, 0.15f)),

        // ── Wheels color (tints the wheels overlay layer) ──
        new ShopItem("wheels_white",  "Classic", ShopCategory.Wheels, 0,  new Color(0.88f, 0.29f, 0.18f)),  // free default = the original red wheels
        new ShopItem("wheels_snow",   "White",  ShopCategory.Wheels, 150, new Color(0.95f, 0.95f, 0.95f)),
        new ShopItem("wheels_red",    "Red",    ShopCategory.Wheels, 250, new Color(1.00f, 0.25f, 0.25f)),
        new ShopItem("wheels_blue",   "Blue",   ShopCategory.Wheels, 250, new Color(0.30f, 0.55f, 1.00f)),
        new ShopItem("wheels_green",  "Green",  ShopCategory.Wheels, 400, new Color(0.30f, 0.85f, 0.40f)),
        new ShopItem("wheels_purple", "Purple", ShopCategory.Wheels, 600, new Color(0.65f, 0.25f, 0.90f)),
        new ShopItem("wheels_gold",   "Gold",   ShopCategory.Wheels, 900, new Color(0.95f, 0.78f, 0.20f)),
        new ShopItem("wheels_xmas",   "Holly",  ShopCategory.Wheels, 5000, new Color(0.20f, 0.70f, 0.35f)),   // Christmas bundle
    };

    /// <summary>Items you can't buy or win from loot boxes (the closed-test reward). Hidden in the shop unless owned.</summary>
    /// <summary>Limited-time items: shown in the LIMITED tab (and their own tab) while the event runs.</summary>
    public static bool IsLimited(ShopItem it) =>
        it != null && (it.category == ShopCategory.Bundle || it.id.StartsWith("deck_xmas_") || it.id == "table_holiday");

    /// <summary>Limited item whose season is over (hidden from the shop and loot boxes unless owned).</summary>
    public static bool IsSeasonOver(ShopItem it) => IsLimited(it) && it.category != ShopCategory.Bundle && !HolidayEvent.Active;

    /// <summary>Anything limited for sale right now? (the LIMITED tab hides when not)</summary>
    public static bool AnyLimitedNow() => HolidayEvent.Active;

    /// <summary>"5 days left" / "Last day!"</summary>
    public static string LeavesText()
    {
        int d = HolidayEvent.DaysLeft;
        return d <= 1 ? "Last day!" : d + " days left";
    }

    public static bool IsExclusive(ShopItem it) => it != null && (it.id == "back_og_tester" || HolidayEvent.IsBundleItem(it.id));

    public static string CategoryName(ShopCategory c)
    {
        switch (c)
        {
            case ShopCategory.CardBack:    return "Card Back";
            case ShopCategory.TableTheme:  return "Table Theme";
            case ShopCategory.CardTheme:   return "Card Theme";
            case ShopCategory.TrackerSkin: return "Tracker Skin";
            case ShopCategory.PowerUp:     return "Power-up";
            case ShopCategory.Skater:      return "Outfit";
            case ShopCategory.Deck:        return "Deck";
            case ShopCategory.Trucks:      return "Trucks";
            case ShopCategory.Wheels:      return "Wheels";
            case ShopCategory.Hat:         return "Hat";
            case ShopCategory.Bundle:      return "Limited";
            default:                       return c.ToString();
        }
    }
}
