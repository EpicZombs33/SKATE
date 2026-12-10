using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using MoreMountains.Feedbacks;
using MoreMountains.FeedbacksForThirdParty;
using MoreMountains.Tools;
using Lofelt.NiceVibrations;

/// <summary>
/// Game-feel layer built with FEEL (MMF_Player) + Nice Vibrations. Sets itself up in the
/// Game scene automatically — no Inspector work. Each game moment gets its own MMF_Player:
///   screen shake (SafeArea), coloured screen flash, a punch on your hand, and phone vibration.
/// Call the static methods from game code, e.g. JuiceFX.TrickMatched(isHuman).
/// Your existing FeedbackManager players (card squash, letter shake, win flash) still run too.
/// Vibration can be switched off in Settings (JuiceFX.VibrationOn).
/// </summary>
public class JuiceFX : MonoBehaviour
{
    static JuiceFX I;

    // ── Vibration setting (used by Settings in both scenes) ──
    const string VibKey = "vibration_on";
    public static bool VibrationOn
    {
        get => PlayerPrefs.GetInt(VibKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(VibKey, value ? 1 : 0);
            PlayerPrefs.Save();
            HapticController.hapticsEnabled = value;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        HapticController.hapticsEnabled = VibrationOn;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "Game" || I != null) return;
        new GameObject("JuiceFX").AddComponent<JuiceFX>();
    }

    // ── colours ──
    static readonly Color Gold   = new Color(1f, 0.8f, 0.2f);
    static readonly Color Red    = new Color(0.9f, 0.1f, 0.1f);
    static readonly Color Orange = new Color(1f, 0.5f, 0.1f);
    static readonly Color Purple = new Color(0.6f, 0.3f, 1f);

    MMPositionShaker shaker;
    Image flash;
    Transform hand;

    // one player per moment
    MMF_Player pMatchYou, pMatchAI, pLetterYou, pLetterAI, pOutYou, pOutAI,
               pBlocked, pYourTurn, pPowerUp, pWin, pLose, pDenied, pDraw, pPlayed, pStamp;

    void Awake() { I = this; }
    void OnDestroy() { if (I == this) I = null; }

    void Start()
    {
        // shake target: the table UI (everything under Canvas/SafeArea)
        GameObject safe = GameObject.Find("Canvas/SafeArea");
        if (safe != null)
        {
            shaker = safe.GetComponent<MMPositionShaker>();
            if (shaker == null) shaker = safe.AddComponent<MMPositionShaker>();
        }
        if (HandUIManager.Instance != null && HandUIManager.Instance.handPanel != null)
            hand = HandUIManager.Instance.handPanel;

        // full-screen flash on its own canvas (above the table, below achievement banners)
        var fgo = new GameObject("JuiceFlash", typeof(RectTransform), typeof(Canvas), typeof(Image));
        fgo.transform.SetParent(transform, false);
        var c = fgo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 400;
        flash = fgo.GetComponent<Image>();
        flash.raycastTarget = false;
        flash.color = new Color(1, 1, 1, 0);
        var rt = (RectTransform)fgo.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;

        //                         shake range, time | flash peak, time | hand punch | vibration
        pMatchYou  = Build("TrickMatchedYou",  10, 0.25f,  0.22f, 0.30f,  1.06f, HapticPatterns.PresetType.MediumImpact);
        pMatchAI   = Build("TrickMatchedAI",    6, 0.20f,  0.12f, 0.25f,  0f,    HapticPatterns.PresetType.None);
        pLetterYou = Build("LetterYou",         0, 0f,     0.35f, 0.45f,  0f,    HapticPatterns.PresetType.HeavyImpact);   // your FeedbackManager already shakes
        pLetterAI  = Build("LetterAI",          8, 0.25f,  0f,    0f,     0f,    HapticPatterns.PresetType.None);
        pOutYou    = Build("EliminatedYou",    34, 0.60f,  0.55f, 0.70f,  0f,    HapticPatterns.PresetType.Failure);
        pOutAI     = Build("EliminatedAI",     16, 0.40f,  0.18f, 0.35f,  0f,    HapticPatterns.PresetType.RigidImpact);
        pBlocked   = Build("BlockedYou",       16, 0.35f,  0.28f, 0.40f,  0f,    HapticPatterns.PresetType.Warning, sideways: true);
        pYourTurn  = Build("YourTurn",          0, 0f,     0f,    0f,     1.05f, HapticPatterns.PresetType.Selection);
        pPowerUp   = Build("PowerUp",           6, 0.25f,  0.30f, 0.40f,  1.04f, HapticPatterns.PresetType.LightImpact);
        pWin       = Build("Win",              12, 0.45f,  0.45f, 0.80f,  0f,    HapticPatterns.PresetType.Success);
        pLose      = Build("Lose",              0, 0f,     0.30f, 0.80f,  0f,    HapticPatterns.PresetType.Failure);
        pDenied    = Build("Denied",            9, 0.20f,  0f,    0f,     0f,    HapticPatterns.PresetType.Warning, sideways: true, shakeHand: true);
        pDraw      = Build("CardDrawn",         0, 0f,     0f,    0f,     0f,    HapticPatterns.PresetType.SoftImpact);
        pPlayed    = Build("CardPlayedYou",     0, 0f,     0f,    0f,     0f,    HapticPatterns.PresetType.LightImpact);
        pStamp     = Build("StampHit",          6, 0.15f,  0f,    0f,     0f,    HapticPatterns.PresetType.LightImpact);
    }

    MMF_Player Build(string name, float shakeRange, float shakeTime, float flashPeak, float flashTime,
                     float handPunch, HapticPatterns.PresetType haptic, bool sideways = false, bool shakeHand = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var p = go.AddComponent<MMF_Player>();

        // screen shake
        MMPositionShaker target = shaker;
        if (shakeHand && hand != null)
        {
            target = hand.GetComponent<MMPositionShaker>();
            if (target == null) target = hand.gameObject.AddComponent<MMPositionShaker>();
        }
        if (shakeRange > 0f && target != null)
        {
            var s = new MMF_PositionShake();
            s.TargetShaker = target;
            s.Duration = shakeTime;
            s.ShakeRange = shakeRange;
            s.ShakeSpeed = sideways ? 28f : 22f;
            s.ShakeMainDirection = sideways ? Vector3.right : Vector3.up;
            s.RandomizeDirection = !sideways;
            Unscaled(s);
            p.AddFeedback(s);
        }

        // screen flash (colour set just before playing)
        if (flashPeak > 0f && flash != null)
        {
            var f = new MMF_ImageAlpha();
            f.BoundImage = flash;
            f.Mode = MMF_ImageAlpha.Modes.OverTime;
            f.Duration = flashTime;
            f.Curve = new MMTweenType(AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
            f.CurveRemapZero = flashPeak;   // starts bright...
            f.CurveRemapOne = 0f;           // ...fades out
            Unscaled(f);
            p.AddFeedback(f);
        }

        // punch on the hand
        if (handPunch > 0f && hand != null)
        {
            var sc = new MMF_Scale();
            sc.AnimateScaleTarget = hand;
            // Additive: grows from the hand's OWN size and returns to it. (Absolute set the scale to
            // 1.0 outright, which shrank the 1.15-scaled hand for the rest of the game.)
            sc.Mode = MMF_Scale.Modes.Additive;
            sc.AnimateScaleDuration = 0.25f;
            sc.RemapCurveZero = 0f;
            sc.RemapCurveOne = (handPunch - 1f) * hand.localScale.x;   // e.g. +6% of 1.15
            var curve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.35f, 1f), new Keyframe(1, 0));
            sc.AnimateScaleTweenX = new MMTweenType(curve);
            sc.AnimateScaleTweenY = new MMTweenType(curve);
            sc.AnimateZ = false;
            Unscaled(sc);
            p.AddFeedback(sc);
        }

        // phone vibration
        if (haptic != HapticPatterns.PresetType.None)
        {
            var h = new MMF_NVPreset();
            h.Preset = haptic;
            p.AddFeedback(h);
        }

        p.Initialization();
        return p;
    }

    // Keep effects running even while something has paused the game (achievement banners do).
    static void Unscaled(MMF_Feedback f)
    {
        if (f.Timing == null) f.Timing = new MMFeedbackTiming();
        f.Timing.TimescaleMode = TimescaleModes.Unscaled;
    }

    void Fire(MMF_Player p, Color flashColor)
    {
        if (p == null) return;
        if (flash != null) flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flash.color.a);
        p.PlayFeedbacks();
    }

    // ═════════ called from game code ═════════
    public static void TrickMatched(bool byYou)   { if (I) I.Fire(byYou ? I.pMatchYou : I.pMatchAI, Gold); }
    public static void LetterTaken(bool you)      { if (I) I.Fire(you ? I.pLetterYou : I.pLetterAI, Red); }
    public static void Eliminated(bool you)       { if (I) I.Fire(you ? I.pOutYou : I.pOutAI, you ? Red : Gold); }
    public static void BlockedYou()               { if (I) I.Fire(I.pBlocked, Orange); }
    public static void YourTurn()                 { if (I) I.Fire(I.pYourTurn, Color.white); }
    public static void PowerUp()                  { if (I) I.Fire(I.pPowerUp, Purple); }
    public static void GameOver(bool youWon)      { if (I) I.Fire(youWon ? I.pWin : I.pLose, youWon ? Gold : Color.black); }
    public static void Denied()                   { if (I) I.Fire(I.pDenied, Color.white); }
    public static void CardDrawn()                { if (I) I.Fire(I.pDraw, Color.white); }
    public static void CardPlayedByYou()          { if (I) I.Fire(I.pPlayed, Color.white); }
    public static void StampHit()                 { if (I) I.Fire(I.pStamp, Color.white); }   // LANDED! / BAILED! stamp
}
