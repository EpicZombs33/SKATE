using System.Collections.Generic;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Analytics;

/// <summary>
/// Thin wrapper over Unity Analytics so the rest of the game can record events with one line and
/// never has to care whether the service came up.
///
/// Every call is wrapped: if Unity Services failed to start, the player is offline, or the SDK
/// throws for any reason, the event is dropped silently. Analytics must never be able to break a
/// game, so nothing in here is allowed to surface an exception to the caller.
///
///   GameAnalytics.MatchStart("Medium");
///   GameAnalytics.Event("shop_opened");
/// </summary>
public static class GameAnalytics
{
    static bool started;

    /// <summary>
    /// Master switch. Set to false and no analytics data is collected or sent. Use this if
    /// the Analytics SDK ever misbehaves; the game plays exactly the same, it just records
    /// nothing. (Unity Services itself still starts, because in-app purchases need it.)
    /// </summary>
    public const bool Enabled = true;

    /// <summary>
    /// Starts at app launch, not when a match starts — the shop and the loot box live on the
    /// main menu, and those events would otherwise be lost until after someone played a game.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Begin();

    /// <summary>Called once at startup. Safe to call more than once.</summary>
    public static async void Begin()
    {
        if (!Enabled || started) return;
        started = true;
        try
        {
            await UnityServicesBoot.Ready();      // shared with IAPManager — never init twice
            // wait for the ad consent check (AdsManager), up to 15 s; where consent is needed
            // and wasn't given, don't collect anything
            for (int i = 0; i < 75 && !AdsManager.ConsentDone; i++) await System.Threading.Tasks.Task.Delay(200);
            if (!ConsentOk()) { started = false; Debug.Log("Analytics off: no consent."); return; }
            AnalyticsService.Instance.StartDataCollection();
            Debug.Log("Analytics started.");
        }
        catch (System.Exception e)
        {
            started = false;
            Debug.LogWarning("Analytics didn't start: " + e.Message);
        }
    }

    // consent not needed here, or given
    static bool ConsentOk()
    {
#if UNITY_EDITOR
        return true;
#else
        try
        {
            var s = GoogleMobileAds.Ump.Api.ConsentInformation.ConsentStatus;
            return s == GoogleMobileAds.Ump.Api.ConsentStatus.NotRequired || s == GoogleMobileAds.Ump.Api.ConsentStatus.Obtained;
        }
        catch { return false; }
#endif
    }

    static bool Ready
    {
        get
        {
            try { return Enabled && started && UnityServices.State == ServicesInitializationState.Initialized; }
            catch { return false; }
        }
    }

    /// <summary>Record an event with no extra data.</summary>
    public static void Event(string name)
    {
        if (!Ready) return;
        try { AnalyticsService.Instance.RecordEvent(name); }
        catch (System.Exception e) { Debug.LogWarning("Analytics event '" + name + "' failed: " + e.Message); }
    }

    /// <summary>Record an event with named values attached.</summary>
    public static void Event(string name, Dictionary<string, object> data)
    {
        if (!Ready) return;
        try
        {
            var ev = new CustomEvent(name);
            foreach (var kv in data) ev[kv.Key] = kv.Value;
            AnalyticsService.Instance.RecordEvent(ev);
        }
        catch (System.Exception e) { Debug.LogWarning("Analytics event '" + name + "' failed: " + e.Message); }
    }

    // ── the events the game records ───────────────────────────────

    public static void MatchStart(string difficulty) =>
        Event("skate_match_start", new Dictionary<string, object> { { "difficulty", difficulty } });

    public static void MatchEnd(string difficulty, int place, int seconds, int lettersTaken) =>
        Event("skate_match_end", new Dictionary<string, object> {
            { "difficulty", difficulty }, { "place", place },
            { "seconds", seconds }, { "letters_taken", lettersTaken } });

    /// <summary>Which tutorial step the player reached. Shows where people give up.</summary>
    public static void TutorialStep(int step) =>
        Event("skate_tutorial_step", new Dictionary<string, object> { { "step", step } });

    public static void TutorialFinished() => Event("skate_tutorial_finished");

    public static void PowerUpUsed(string id) =>
        Event("skate_powerup_used", new Dictionary<string, object> { { "powerup", id } });

    public static void LootBoxOpened(int total) =>
        Event("skate_lootbox_opened", new Dictionary<string, object> { { "total_opened", total } });

    public static void ShopPurchase(string itemId, int price) =>
        Event("skate_shop_purchase", new Dictionary<string, object> { { "item", itemId }, { "price", price } });

    public static void AdWatched() => Event("skate_ad_watched");

    public static void ShopOpened() => Event("skate_shop_opened");
}
