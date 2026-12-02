using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Tools > Sound - Assign New SFX.
/// Imports the clips in Assets/Audio/SFX with mobile-friendly settings and drops each one into the
/// matching slot on SoundManager in the open scene. If the scene has no SoundManager (MainMenu), it
/// makes one with an AudioSource so the menu has sound too. Safe to re-run.
/// </summary>
public static class SoundSetup
{
    const string Dir = "Assets/Audio/SFX";

    [MenuItem("Tools/Sound - Assign New SFX")]
    static void Assign()
    {
        var scene = EditorSceneManager.GetActiveScene();
        bool menu = scene.name != "Game";

        SoundManager sm = Object.FindObjectOfType<SoundManager>(true);
        Undo.SetCurrentGroupName("Sound - Assign New SFX");
        int group = Undo.GetCurrentGroup();

        if (sm == null)
        {
            var go = new GameObject("SoundManager");
            Undo.RegisterCreatedObjectUndo(go, "SoundManager");
            sm = Undo.AddComponent<SoundManager>(go);
            var src = Undo.AddComponent<AudioSource>(go);
            src.playOnAwake = false;
            sm.audioSource = src;
            sm.useFeelAudio = false;        // no MMSoundManager in this scene — use the AudioSource
            Debug.Log("Sound: created a SoundManager in " + scene.name + ".");
        }
        else if (sm.audioSource == null)
        {
            var src = sm.GetComponent<AudioSource>();
            if (src == null) { src = Undo.AddComponent<AudioSource>(sm.gameObject); src.playOnAwake = false; }
            Undo.RecordObject(sm, "Fallback source");
            sm.audioSource = src;           // fallback so a missing MMSoundManager never means silence
        }

        Undo.RecordObject(sm, "Clips");
        sm.cardPlayed      = Clip("card_play");
        sm.cardDraw        = Clip("card_draw");
        sm.cardDenied      = Clip("card_denied");
        sm.gameStart       = Clip("game_start");
        sm.letterReceived  = Clip("letter_received");
        sm.letterRecovered = Clip("letter_recovered");
        sm.playerBlocked   = Clip("player_blocked");
        sm.trickMatch      = Clip("trick_match");
        sm.trickPlayed     = Clip("trick_played");
        sm.trickLand       = Clip("trick_land");
        sm.buttonClick     = Clip("button_click");
        sm.turnStart       = Clip("turn_start");
        sm.winSound        = Clip("win");
        sm.loseSound       = Clip("lose");
        sm.achievement     = Clip("achievement");
        sm.powerUp         = Clip("power_up");

        sm.cardPlayedVariants  = Clips("card_play_2", "card_play_3");
        sm.cardDrawVariants    = Clips("card_draw_2");
        sm.trickPlayedVariants = Clips("trick_played_2");

        // SoundManager is DontDestroyOnLoad and MainMenu loads first, so the MainMenu one survives
        // into the Game scene and the Game one destroys itself. That means the music clip has to be
        // set here too, or starting a game from the menu would leave the whole game silent.
        if (sm.backgroundMusic == null)
        {
            const string musicPath = "Assets/Feel/FeelDemos/Wheel/Sounds/FeelWheelMusic.wav";
            var music = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
            if (music != null) sm.backgroundMusic = music;
            else Debug.LogWarning("Sound: couldn't find the music clip at " + musicPath + " — set Background Music by hand.");
        }

        EditorUtility.SetDirty(sm);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Sound: 16 clips + 4 variants assigned in " + scene.name + ". Press Ctrl+S to save.");
    }

    static AudioClip[] Clips(params string[] names)
    {
        var list = new System.Collections.Generic.List<AudioClip>();
        foreach (var n in names) { var c = Clip(n); if (c != null) list.Add(c); }
        return list.ToArray();
    }

    static AudioClip Clip(string name)
    {
        string path = Dir + "/" + name + ".wav";
        var imp = AssetImporter.GetAtPath(path) as AudioImporter;
        if (imp == null) { Debug.LogWarning("Sound: missing " + path); return null; }

        var s = imp.defaultSampleSettings;
        s.loadType             = AudioClipLoadType.DecompressOnLoad;   // tiny clips: no streaming hitch
        s.compressionFormat    = AudioCompressionFormat.PCM;
        s.preloadAudioData     = true;
        if (imp.defaultSampleSettings.loadType != s.loadType ||
            imp.defaultSampleSettings.compressionFormat != s.compressionFormat ||
            imp.forceToMono != true)
        {
            imp.defaultSampleSettings = s;
            imp.forceToMono = true;
            imp.loadInBackground = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
