using UnityEditor;
using UnityEditor.SceneManagement;

// Makes the Play button start from the first enabled scene in Build Settings (the main menu),
// whatever scene is open, so play mode matches the built game. Toggle it off from the Tools menu
// to play the open scene directly, e.g. when iterating on Testing.unity.
[InitializeOnLoad]
public static class PlayFromFirstScene
{
    private const string MenuPath = "Tools/Little Prince/Play From Main Menu";
    private const string PrefKey = "littlePrince.playFromFirstScene";

    static PlayFromFirstScene()
    {
        EditorBuildSettings.sceneListChanged += Apply;
        // AssetDatabase is not ready inside the static constructor on editor startup
        EditorApplication.delayCall += Apply;
    }

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    private static void Apply()
    {
        // Level01Builder restores the previous start scene after its direct play session.
        if (SessionState.GetBool("lp.level01.restoreStart", false)) return;
        Menu.SetChecked(MenuPath, Enabled);
        EditorSceneManager.playModeStartScene = Enabled ? FirstBuildScene() : null;
    }

    private static SceneAsset FirstBuildScene()
    {
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                return AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path);
        }
        return null;
    }
}
