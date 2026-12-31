using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level02CheckLauncher
{
    const string ScenePath = "Assets/Levels/Level02/Scenes/Level02.unity";

    [InitializeOnLoadMethod]
    static void Register()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("lp.level02.walkthrough", false))
            {
                SessionState.SetBool("lp.level02.walkthrough", false);
                new GameObject("Level02 route verification").AddComponent<Level02Walkthrough>();
            }
        };
    }

    [MenuItem("Tools/Little Prince/Level02/Run Continuous Walkthrough")]
    static void Walkthrough() { SessionState.SetBool("lp.level02.walkthrough", true); Play(); }

    // Plays Level02 directly; the previous play-mode start scene is restored on return to edit mode.
    [MenuItem("Tools/Little Prince/Level02/Play Level Directly")]
    public static void Play()
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetString("lp.level01.previousStart", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool("lp.level01.restoreStart", true);
        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
