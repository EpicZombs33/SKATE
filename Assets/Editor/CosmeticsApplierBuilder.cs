using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Run with the Game scene open: Tools > Add Cosmetics Applier
/// Ensures a single CosmeticsApplier exists so equipped card backs / table themes
/// take effect when the game loads. Safe to run more than once.
/// </summary>
public static class CosmeticsApplierBuilder
{
    [MenuItem("Tools/Add Cosmetics Applier")]
    public static void Build()
    {
        if (Object.FindFirstObjectByType<CosmeticsApplier>() != null)
        {
            Debug.Log("CosmeticsApplier already present — nothing to do.");
            return;
        }

        GameObject go = new GameObject("CosmeticsApplier");
        go.AddComponent<CosmeticsApplier>();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("CosmeticsApplier added to the scene.");
        Selection.activeGameObject = go;
    }
}
