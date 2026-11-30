using UnityEngine;

/// <summary>
/// Rewarded ad wrapper. Uses Unity Ads SDK when available.
///
/// SETUP (one-time):
///   1. Window > Package Manager > search "Advertisement Legacy" > Install
///   2. Edit > Project Settings > Services > Ads — enable and paste your Game ID
///      (get one free at dashboard.unity3d.com)
///   3. Set the gameId field below in the Inspector (or paste directly here).
///   4. Set rewardAmount to how many tokens a successful ad earns.
///
/// Until the SDK is installed this script compiles fine but ads are skipped.
/// </summary>
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance;

    [Header("Unity Ads Settings")]
    public string androidGameId = "";   // from Unity Dashboard
    public string iosGameId     = "";
    public string rewardedAdId  = "Rewarded_Android";  // placement ID
    public int    rewardAmount  = 150;  // Skate Tokens per successful ad

    [Header("Cooldown")]
    public float cooldownSeconds = 300f;    // 5 minutes between ads
    float _lastAdTime = -999f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitAds();
    }

    void InitAds()
    {
#if UNITY_ADS
        string id = Application.platform == RuntimePlatform.IPhonePlayer ? iosGameId : androidGameId;
        if (!string.IsNullOrEmpty(id))
            Advertisement.Initialize(id, testMode: Debug.isDebugBuild);
#endif
    }

    public bool IsReady()
    {
        if (Time.time - _lastAdTime < cooldownSeconds) return false;
#if UNITY_ADS
        return Advertisement.IsReady(rewardedAdId);
#else
        return false;
#endif
    }

    public void ShowRewardedAd()
    {
        if (!IsReady())
        {
            UIManager.Instance?.UpdateStatus("No ad available right now — try again later.");
            return;
        }

#if UNITY_ADS
        Advertisement.Show(rewardedAdId, new ShowOptions
        {
            resultCallback = result =>
            {
                _lastAdTime = Time.time;
                if (result == ShowResult.Finished)
                {
                    Economy.Add(rewardAmount);
                    UIManager.Instance?.UpdateStatus("Ad reward: +" + rewardAmount + " " + Economy.TokenName + "!");
                    Debug.Log("Ad reward granted: " + rewardAmount + " tokens.");
                }
            }
        });
#endif
    }
}
