using UnityEditor;
using UnityEngine;

/// <summary>
/// Testing helpers for the coin economy. Tools > Coins ...
/// </summary>
public static class EconomyDebug
{
    [MenuItem("Tools/Coins/Add 500")]
    public static void Add500()
    {
        Economy.Add(500);
        Debug.Log("Added 500 coins. Balance: " + Economy.Coins);
    }

    [MenuItem("Tools/Coins/Reset to 0")]
    public static void Reset()
    {
        Economy.DebugSet(0);
        Debug.Log("Coins reset to 0.");
    }

    [MenuItem("Tools/Coins/Show Balance")]
    public static void Show()
    {
        EditorUtility.DisplayDialog("Coins", "Current balance: " + Economy.Coins + " coins", "OK");
    }
}
