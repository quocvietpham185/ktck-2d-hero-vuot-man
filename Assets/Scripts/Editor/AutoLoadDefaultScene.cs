#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AutoLoadDefaultScene
{
    private const string HomeScenePath = "Assets/Scenes/00_Home.unity";
    private const string SessionFlag = "KTCK_AutoLoadedHomeScene";

    static AutoLoadDefaultScene()
    {
        EditorApplication.delayCall += TryOpenHomeIfUntitled;
    }

    private static void TryOpenHomeIfUntitled()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool(SessionFlag, false)) return;
        SessionState.SetBool(SessionFlag, true);

        if (!File.Exists(HomeScenePath)) return;
        Scene active = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(active.path) && active.rootCount <= 2)
            EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
    }
}
#endif
