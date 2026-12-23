using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;

/// <summary>
/// Rewarded ads through Google AdMob.
///
/// While "Use Test Ads" is checked, every ad is a Google test ad (labeled "Test Ad"),
/// so it's safe to tap during development and the beta. At launch: uncheck it in the
/// Inspector, bump the Bundle Version Code, and build.
///
/// Other scripts only need two calls:
///   AdsManager.Instance.IsReady()         - true when an ad is loaded and the cooldown is over
///   AdsManager.Instance.ShowRewardedAd()  - shows the ad; tokens are added if it's watched to the end
/// </summary>
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance;

    [Header("AdMob")]
    [Tooltip("Keep checked until launch. Shows only Google test ads.")]
    public bool useTestAds = true;

    [Tooltip("Your real rewarded ad unit ID from AdMob (the one with the /).")]
    public string androidAdUnitId = "ca-app-pub-5908998007793349/6144441094";

    // Google's official sample rewarded ad unit for Android (always serves test ads).
    const string TestAdUnitId = "ca-app-pub-3940256099942544/5224354917";

    [Header("Reward")]
    public int rewardAmount = 40;           // Skate Tokens per fully watched ad

    [Header("Cooldown")]
    public float cooldownSeconds = 300f;    // 5 minutes between ads
    float _lastAdTime = -999f;

    RewardedAd _rewardedAd;
    bool _initialized;

    string AdUnitId => useTestAds ? TestAdUnitId : androidAdUnitId;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        useTestAds = false;     // release builds always show real ads, whatever the Inspector box says
#endif
    }

    // ── Consent (Google UMP): required before ads in the EEA/UK. Set up the message in
    //    AdMob > Privacy & messaging. Outside those regions it says "not required" and moves on. ──
    /// <summary>True once the consent check has finished (answered, not needed, or failed).</summary>
    public static bool ConsentDone { get; private set; }
    bool _initStarted;

    /// <summary>Show the PRIVACY button in Settings (EEA/UK players who must be able to change consent).</summary>
    public static bool PrivacyOptionsRequired
    {
        get
        {
            try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
            catch { return false; }
        }
    }

    /// <summary>Re-opens Google's consent form so the player can change their choice.</summary>
    public static void ShowPrivacyOptions()
    {
        ConsentForm.ShowPrivacyOptionsForm(err =>
        {
            if (err != null) Debug.LogWarning("Privacy options form: " + err.Message);
            if (Instance != null && ConsentInformation.CanRequestAds()) Instance.InitAds();
        });
    }

    void Start()
    {
        // Run AdMob callbacks on Unity's main thread so they can safely touch UI and tokens.
        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        // Consent from a past session is still good: start ads right away.
        if (ConsentInformation.CanRequestAds()) InitAds();

        ConsentInformation.Update(new ConsentRequestParameters(), updateErr =>
        {
            if (updateErr != null) Debug.LogWarning("Consent info: " + updateErr.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(formErr =>
            {
                if (formErr != null) Debug.LogWarning("Consent form: " + formErr.Message);
                ConsentDone = true;
                if (ConsentInformation.CanRequestAds()) InitAds();
            });
        });
    }

    void InitAds()
    {
        if (_initStarted) return;
        _initStarted = true;
        MobileAds.Initialize(status =>
        {
            _initialized = true;
            LoadAd();
        });
    }

    void LoadAd()
    {
        if (!_initialized) return;

        if (_rewardedAd != null)
        {
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }

        RewardedAd.Load(AdUnitId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("Rewarded ad failed to load: " + error);
                return;
            }

            _rewardedAd = ad;

            // When the player closes the ad, get the next one ready.
            ad.OnAdFullScreenContentClosed += () => LoadAd();
            ad.OnAdFullScreenContentFailed += (AdError err) =>
            {
                Debug.LogWarning("Rewarded ad failed to show: " + err);
                LoadAd();
            };
        });
    }

    // ── Daily cap ──────────────────────────────────────────────────
    // Set in code on purpose so an old value saved on the scene object can't override it.
    public const int TokensPerAd = 20;
    public const int MaxAdsPerDay = 5;
    const string AdDayKey = "ads_day", AdCountKey = "ads_count";

    static string Today => System.DateTime.Now.ToString("yyyy-MM-dd");
    public static int AdsWatchedToday() =>
        PlayerPrefs.GetString(AdDayKey, "") == Today ? PlayerPrefs.GetInt(AdCountKey, 0) : 0;
    public static int AdsLeftToday() => Mathf.Max(0, MaxAdsPerDay - AdsWatchedToday());
    static void CountAd()
    {
        int n = AdsWatchedToday() + 1;
        PlayerPrefs.SetString(AdDayKey, Today);
        PlayerPrefs.SetInt(AdCountKey, n);
        PlayerPrefs.Save();
    }

    public bool IsReady()
    {
        if (AdsLeftToday() <= 0) return false;
        if (Time.time - _lastAdTime < cooldownSeconds) return false;
        return _rewardedAd != null && _rewardedAd.CanShowAd();
    }

    /// <summary>Seconds left on the cooldown, or 0 if it's not that holding things up
    /// (e.g. the ad itself hasn't finished loading yet).</summary>
    public float CooldownSecondsLeft() => Mathf.Max(0f, cooldownSeconds - (Time.time - _lastAdTime));

    /// <summary>True once an ad has actually finished loading and is sitting ready to show
    /// (independent of the cooldown) -- lets the UI tell "still loading" apart from "on cooldown".</summary>
    public bool HasLoadedAd() => _rewardedAd != null && _rewardedAd.CanShowAd();

    public void ShowRewardedAd()
    {
        if (AdsLeftToday() <= 0)
        {
            UIManager.Instance?.UpdateStatus("That's all the ads for today. Come back tomorrow!");
            return;
        }
        if (!IsReady())
        {
            UIManager.Instance?.UpdateStatus("No ad available right now — try again later.");
            if (_rewardedAd == null) LoadAd();
            return;
        }

        _lastAdTime = Time.time;
        _rewardedAd.Show((Reward reward) =>
        {
            CountAd();
            Economy.Add(TokensPerAd);
            GameAnalytics.AdWatched();
            UIManager.Instance?.UpdateStatus("Ad reward: +" + TokensPerAd + " " + Economy.TokenName + "!");
            Debug.Log("Ad reward granted: " + TokensPerAd + " tokens.");
        });
    }

    void OnDestroy()
    {
        if (Instance == this && _rewardedAd != null) _rewardedAd.Destroy();
    }
}
