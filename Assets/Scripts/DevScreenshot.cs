using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Editor only: press F12 while playing to save a full-resolution screenshot to
/// SKATE/_import/screens/ (for Play Store pictures). Does nothing in a real build.
/// </summary>
public class DevScreenshot : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor) return;
        var go = new GameObject("DevScreenshot");
        DontDestroyOnLoad(go);
        go.AddComponent<DevScreenshot>();
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f12Key.wasPressedThisFrame) return;
        string dir = System.IO.Path.Combine(Application.dataPath, "../_import/screens");
        System.IO.Directory.CreateDirectory(dir);
        string file = System.IO.Path.Combine(dir, "shot_" + System.DateTime.Now.ToString("HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(file);
        Debug.Log("Screenshot saved: " + file);
    }
}
