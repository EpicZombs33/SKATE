using UnityEngine;
using MoreMountains.Tools;

/// <summary>
/// Central sound manager. Attach to a persistent GameObject in the scene.
///
/// SCENE SETUP:
///   1. Create an empty GameObject called "SoundManager", attach this script.
///   2. Add an AudioSource to it and assign it to "audioSource" (used as a fallback).
///   3. Drag AudioClips into each slot in the Inspector.
///
/// TO PLAY THROUGH FEEL (recommended, "Use Feel Audio" ON):
///   Add ONE more GameObject called "MMSoundManager" and add the FEEL
///   "MM Sound Manager" component to it. All SFX then route through FEEL's audio
///   system (pooled SFX track + pitch variation). If no MMSoundManager is found,
///   playback automatically falls back to the AudioSource above.
///
/// FEEL DEMO SOUNDS: browse Assets/Feel/ — the demo folders contain .wav/.ogg clips.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Source")]
    public AudioSource audioSource;

    [Header("Card Sounds")]
    public AudioClip cardPlayed;       // human plays any card
    public AudioClip cardDraw;         // drawing a card from the pile
    public AudioClip cardDenied;       // invalid play attempt
    public AudioClip gameStart;        // shuffle / deal at the start of a game

    [Header("Game Events")]
    public AudioClip letterReceived;   // player gets a letter
    public AudioClip letterRecovered;  // recovery card used
    public AudioClip playerBlocked;    // obstacle played on human
    public AudioClip trickMatch;       // trick successfully matched

    [Header("Trick Animations")]
    public AudioClip trickPlayed;      // trick card played (before animation)
    public AudioClip trickLand;        // plays when animation finishes

    [Header("UI")]
    public AudioClip buttonClick;      // End Turn / Take Letter buttons
    public AudioClip turnStart;        // your turn begins

    [Header("Game End")]
    public AudioClip winSound;
    public AudioClip loseSound;

    [Header("Rewards")]
    public AudioClip achievement;      // achievement / mission banner
    public AudioClip powerUp;          // a power-up is used

    [Header("Volume")]
    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("FEEL Routing")]
    [Tooltip("Route SFX through FEEL's MMSoundManager (needs an MMSoundManager in the scene). " +
             "Falls back to the AudioSource above if none is found.")]
    public bool useFeelAudio = true;
    [Tooltip("Random pitch wobble per play so repeated sounds don't feel robotic (FEEL route only).")]
    [Range(0f, 0.3f)] public float pitchVariation = 0.06f;

    [Header("Sound Variety (optional — extra clips picked at random alongside the main one)")]
    public AudioClip[] cardPlayedVariants;
    public AudioClip[] cardDrawVariants;
    public AudioClip[] trickPlayedVariants;

    [Header("Music")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float musicVolume = 0.3f;
    public bool playMusicOnStart = true;

    // Stored reference to the currently-playing music AudioSource so we can change
    // its volume live without starting a second (stacked) looping track.
    AudioSource musicSource;

    // Saved volume settings (set from the Settings screen)
    public const string SfxKey   = "vol_sfx";
    public const string MusicKey = "vol_music";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Load saved volumes
        volume      = PlayerPrefs.GetFloat(SfxKey,   volume);
        musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
    }

    void Start()
    {
        if (playMusicOnStart) PlayMusic();
    }

    // When this object goes away (e.g. it lived in the Game scene and that scene unloaded),
    // clear the static pointer. Otherwise "SoundManager.Instance?.Play..." still finds the
    // destroyed object and throws MissingReferenceException.
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── Volume settings (static so the Settings menu works in any scene) ──
    public static float GetSfxVolume()   => PlayerPrefs.GetFloat(SfxKey,   0.8f);
    public static float GetMusicVolume() => PlayerPrefs.GetFloat(MusicKey, 0.3f);

    public static void SetSfxVolume(float v)
    {
        // Round to one decimal so repeated ±0.1 steps always land on clean values (0.0, 0.1 …)
        v = Mathf.Round(Mathf.Clamp01(v) * 10f) / 10f;
        PlayerPrefs.SetFloat(SfxKey, v); PlayerPrefs.Save();
        if (Instance != null) Instance.volume = v;
    }

    public static void SetMusicVolume(float v)
    {
        v = Mathf.Round(Mathf.Clamp01(v) * 10f) / 10f;
        PlayerPrefs.SetFloat(MusicKey, v); PlayerPrefs.Save();
        if (Instance == null) return;
        Instance.musicVolume = v;
        if (v <= 0f)
        {
            Instance.StopMusic();
        }
        else if (Instance.musicSource != null && Instance.musicSource.isPlaying)
        {
            Instance.musicSource.volume = v;   // live volume change — no restart
        }
        else
        {
            Instance.PlayMusic();   // nothing playing yet — start it
        }
    }

    // ── Public API ────────────────────────────────────────────────────────

    public void PlayCardPlayed()    => PlayVaried(cardPlayed, cardPlayedVariants);
    public void PlayCardDraw()      => PlayVaried(cardDraw, cardDrawVariants);
    public void PlayCardDenied()    { Play(cardDenied); JuiceFX.Denied(); }   // + "no" wiggle on the hand
    public void PlayGameStart()       => Play(gameStart);
    public void PlayLetterReceived()  => Play(letterReceived);
    public void PlayLetterRecovered() => Play(letterRecovered);
    public void PlayPlayerBlocked()   { AudioClip c = PickSfx("obstacle_stop"); Play(c != null ? c : playerBlocked); }   // skid to a stop
    public void PlayTrickMatch()      => Play(trickMatch);
    public void PlayTrickPlayed()     => PlayVaried(trickPlayed, trickPlayedVariants);

    // ── Per-trick sounds ─────────────────────────────────────────
    // Clips in Assets/Resources/SFX are used automatically. A name can have up to 3 takes
    // (name, name_2, name_3) and one is picked at random so repeats don't sound the same.
    //   trick_pop    Ollie, Pop-Shove-It, Tail Grab
    //   trick_flip   Kickflip, Heelflip, Impossible
    //   trick_grind  50-50 Grind, 5-0 Grind, Nosegrind
    //   trick_slide  Noseslide
    //   trick_land   LANDED! (pop tricks)     trick_land_air  LANDED! (flip tricks)
    //   grind_land   LANDED! (grinds/slides)  trick_bail      BAILED!
    //   obstacle_stop  you hit an obstacle (blocked)
    //   eliminated   someone spells S-K-A-T-E
    // Missing clip = the old sound plays instead, so nothing ever goes silent.
    readonly System.Collections.Generic.Dictionary<string, AudioClip> sfxCache =
        new System.Collections.Generic.Dictionary<string, AudioClip>();

    AudioClip Sfx(string name)
    {
        if (!sfxCache.TryGetValue(name, out AudioClip c))
        {
            c = Resources.Load<AudioClip>("SFX/" + name);
            sfxCache[name] = c;
        }
        return c;
    }

    // A random take of this sound (name, name_2, name_3), or null if there are none.
    AudioClip PickSfx(string name)
    {
        var takes = new System.Collections.Generic.List<AudioClip>(3);
        foreach (string n in new[] { name, name + "_2", name + "_3" })
        {
            AudioClip c = Sfx(n);
            if (c != null) takes.Add(c);
        }
        return takes.Count == 0 ? null : takes[UnityEngine.Random.Range(0, takes.Count)];
    }

    static string TrickGroup(string trick)
    {
        switch (trick)
        {
            case "Kickflip": case "Heelflip": case "Impossible":
            case "Varial Flip": case "360 Flip": case "Hardflip":           return "trick_flip";
            case "50-50 Grind": case "5-0 Grind": case "Nosegrind":
            case "Smith Grind":                                             return "trick_grind";
            case "Noseslide": case "Boardslide":                            return "trick_slide";
            default:                                                        return "trick_pop";
        }
    }

    string lastTrickGroup = "trick_pop";    // so the LANDED! sound fits the trick that was just played

    /// <summary>The sound for this trick's group, or the normal trick sound if that clip isn't in yet.</summary>
    public void PlayTrickSound(string trick)
    {
        lastTrickGroup = TrickGroup(trick);
        AudioClip c = PickSfx(lastTrickGroup);
        if (c != null) Play(c); else PlayTrickPlayed();
    }

    // ── trick sound timed to the pop ──
    // QueueTrickSound holds the sound; the trick animation calls PlayQueuedTrickSound on the frame
    // the tail snaps. If no pixel animation picks it up (2 frames), it just plays right away.
    string queuedTrick;
    int queuedId;

    public void QueueTrickSound(string trick)
    {
        queuedTrick = trick; queuedId++;
        StartCoroutine(QueuedTrickFallback(queuedId));
    }

    public void PlayQueuedTrickSound()
    {
        if (queuedTrick == null) return;
        string t = queuedTrick; queuedTrick = null;
        PlayTrickSound(t);
    }

    System.Collections.IEnumerator QueuedTrickFallback(int id)
    {
        yield return null; yield return null;
        float waited = 0f;
        while (id == queuedId && queuedTrick != null && waited < 4f &&
               TrickAnimationUI.Instance != null && TrickAnimationUI.Instance.PopPending)
        { waited += Time.unscaledDeltaTime; yield return null; }
        if (id == queuedId) PlayQueuedTrickSound();
    }

    /// <summary>LANDED!: grind landing for grinds/slides, a big landing for flips, a normal one otherwise.</summary>
    public void PlayLandSound()
    {
        AudioClip c = null;
        if (lastTrickGroup == "trick_grind" || lastTrickGroup == "trick_slide") c = PickSfx("grind_land");
        else if (lastTrickGroup == "trick_flip") c = PickSfx("trick_land_air");
        if (c == null) c = PickSfx("trick_land");
        if (c != null) Play(c);
    }

    // Crash recordings, picked at random so bails don't all sound the same.
    public void PlayBailSound()
    {
        AudioClip c = PickSfx("trick_bail");
        if (c != null) Play(c); else PlayPlayerBlocked();
    }

    public void PlayEliminated() { AudioClip c = Sfx("eliminated"); if (c != null) Play(c); }
    public void PlayTrickLand()       => Play(trickLand);
    // Buttons click by themselves now (ButtonClicks.cs hooks every button), so this only plays
    // the old click when that isn't running — otherwise you'd hear two clicks.
    public void PlayButtonClick()     { if (!ButtonClicks.Active) Play(buttonClick); }
    public void PlayTurnStart()       => Play(turnStart);
    public void PlayWin()             => Play(winSound);
    public void PlayLose()            => Play(loseSound);
    public void PlayAchievement()     => Play(achievement != null ? achievement : winSound);
    public void PlayPowerUp()         => Play(powerUp != null ? powerUp : trickMatch);

    // Loops a music clip on FEEL's dedicated Music track (needs an MMSoundManager).
    public void PlayMusic()
    {
        if (backgroundMusic == null || musicVolume <= 0f) { StopMusic(); return; }

        // If the same clip is already playing, just sync the volume — never stack a new loop.
        if (musicSource != null && musicSource.isPlaying && musicSource.clip == backgroundMusic)
        {
            musicSource.volume = musicVolume;
            return;
        }

        StopMusic();   // stop any leftover from a previous track

        if (useFeelAudio)
        {
            musicSource = MMSoundManagerSoundPlayEvent.Trigger(
                backgroundMusic,
                MMSoundManager.MMSoundManagerTracks.Music,
                transform.position,
                loop:   true,
                volume: musicVolume);
        }
        else if (audioSource != null)
        {
            audioSource.clip   = backgroundMusic;
            audioSource.loop   = true;
            audioSource.volume = musicVolume;
            audioSource.Play();
            musicSource = audioSource;
        }
    }

    void StopMusic()
    {
        if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
        musicSource = null;
    }

    // Picks randomly between the main clip and any variants, then plays it.
    void PlayVaried(AudioClip main, AudioClip[] variants)
    {
        if (variants != null && variants.Length > 0)
        {
            int total = variants.Length + (main != null ? 1 : 0);
            int r = UnityEngine.Random.Range(0, total);
            if (main != null)
            {
                if (r == 0) { Play(main); return; }
                r--;
            }
            Play(variants[r]);
            return;
        }
        Play(main);
    }

    void Play(AudioClip clip)
    {
        if (clip == null || volume <= 0f) return;

        // Preferred: play through FEEL's MMSoundManager (pooled SFX track + pitch variation).
        if (useFeelAudio)
        {
            float pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
            AudioSource played = MMSoundManagerSoundPlayEvent.Trigger(
                clip,
                MMSoundManager.MMSoundManagerTracks.Sfx,
                transform.position,
                volume: volume,
                pitch:  pitch);

            if (played != null) return;   // FEEL handled it (an MMSoundManager is in the scene)
        }

        // Fallback: plain AudioSource, so sound still works without an MMSoundManager.
        if (audioSource != null) audioSource.PlayOneShot(clip, volume);
    }
}
