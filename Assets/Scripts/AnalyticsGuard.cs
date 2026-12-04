using System.Reflection;
using UnityEngine;

/// <summary>
/// Works around a bug in Unity's Analytics package (com.unity.services.analytics).
///
/// The SDK creates a hidden "AnalyticsContainer" GameObject and only attaches the
/// analytics service to it a few lines later. A fresh component is ENABLED by default,
/// so if anything goes wrong in between, the container is left running with no service
/// attached — and its Update() then throws a NullReferenceException on EVERY FRAME for
/// the rest of the session. Thousands of them, drowning the Console and costing real
/// frame time on a phone.
///
/// This finds a container in that broken state and switches it off. A container that is
/// working properly is never touched, so analytics keeps recording normally.
///
/// The underlying cause in this project was GameAnalytics and IAPManager both calling
/// UnityServices.InitializeAsync() at once — fixed in UnityServicesBoot.cs. This stays
/// as cheap insurance in case the timing goes differently on a slower phone. It sweeps
/// three times in the first 12 seconds, then deletes itself.
/// </summary>
public class AnalyticsGuard : MonoBehaviour
{
    // The container is built asynchronously, so check a few times early then stop.
    // FindObjectsByType isn't free, so this deliberately runs 3 times, not every frame.
    static readonly float[] CheckAt = { 1f, 4f, 12f };

    float startedAt;
    int   nextIndex;
    bool  reported;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("AnalyticsGuard");
        DontDestroyOnLoad(go);
        go.AddComponent<AnalyticsGuard>();
    }

    void Awake()
    {
        startedAt = Time.unscaledTime;
    }

    void Update()
    {
        if (nextIndex >= CheckAt.Length) { Destroy(gameObject); return; }
        if (Time.unscaledTime - startedAt < CheckAt[nextIndex]) return;
        nextIndex++;
        Sweep();
    }

    void Sweep()
    {
        int total = 0, broken = 0, working = 0;

        var all = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in all)
        {
            if (mb == null) continue;
            System.Type t = mb.GetType();
            if (t.Name != "AnalyticsContainer") continue;

            total++;

            FieldInfo f = t.GetField("m_Service", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f == null) continue;                       // package changed — leave it alone

            if (f.GetValue(mb) != null) { working++; continue; }

            broken++;
            if (mb.enabled)
            {
                mb.enabled = false;
                Debug.LogWarning("ANALYTICS GUARD: switched off an AnalyticsContainer with no service " +
                                 "attached (scene: " + mb.gameObject.scene.name +
                                 ", object: " + mb.gameObject.name + "). That's what was spamming the Console.");
            }
        }

        if (!reported && total > 0)
        {
            reported = true;
            Debug.Log("ANALYTICS GUARD: found " + total + " AnalyticsContainer(s) — " +
                      working + " wired up, " + broken + " with no service.");
        }
    }
}
