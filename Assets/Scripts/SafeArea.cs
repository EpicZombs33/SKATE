using UnityEngine;

/// <summary>
/// Insets a UI container to the device "safe area" so nothing important hides under
/// notches, punch-hole cameras, or rounded corners on phones. Re-applies automatically
/// on rotation / resolution change. On PC and in the editor the safe area is the whole
/// screen, so this is a no-op there.
///
/// SETUP:
///   1. Create a child of your Canvas named "SafeArea".
///   2. Anchor it to stretch full-screen (anchors min 0,0 / max 1,1, all offsets 0).
///   3. Attach this script to it.
///   4. Move your game UI (piles, hand, buttons, trackers) UNDER this SafeArea object.
///      Full-screen backgrounds can stay outside it if you want them edge-to-edge.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform rt;
    Rect lastSafe = Rect.zero;
    Vector2Int lastResolution = Vector2Int.zero;
    ScreenOrientation lastOrientation;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        Apply();
    }

    void Update()
    {
        // Re-apply only when something actually changed (rotation, resize, etc.)
        if (Screen.safeArea != lastSafe ||
            Screen.width != lastResolution.x ||
            Screen.height != lastResolution.y ||
            Screen.orientation != lastOrientation)
        {
            Apply();
        }
    }

    void Apply()
    {
        lastSafe = Screen.safeArea;
        lastResolution = new Vector2Int(Screen.width, Screen.height);
        lastOrientation = Screen.orientation;

        if (Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 anchorMin = lastSafe.position;
        Vector2 anchorMax = lastSafe.position + lastSafe.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        // Guard against bad values (some platforms report 0 before first frame)
        if (anchorMin.x < 0f || anchorMin.y < 0f || anchorMax.x > 1f || anchorMax.y > 1f) return;
        if (anchorMax.x <= anchorMin.x || anchorMax.y <= anchorMin.y) return;

        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
