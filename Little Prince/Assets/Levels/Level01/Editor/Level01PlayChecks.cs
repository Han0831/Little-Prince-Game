using UnityEditor;
using UnityEngine;

public static class Level01CheckLauncher
{
    [InitializeOnLoadMethod]
    static void Register()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("lp.level01.checks", false))
            {
                SessionState.SetBool("lp.level01.checks", false);
                if(SessionState.GetBool("lp.level01.walkthrough",false))
                { SessionState.SetBool("lp.level01.walkthrough",false);new GameObject("Continuous route verification").AddComponent<Level01Walkthrough>(); }
                else new GameObject("Level01 verification (play mode only)").AddComponent<Level01PlayChecks>();
            }
        };
    }
    [MenuItem("Tools/Little Prince/Level01/Run Continuous Walkthrough")]
    static void Walkthrough() { SessionState.SetBool("lp.level01.walkthrough",true);Run(); }
    [MenuItem("Tools/Little Prince/Level01/Export Current Game View")]
    static void Preview() { if (EditorApplication.isPlaying) ScreenCapture.CaptureScreenshot("/private/tmp/lp-level01-review.png"); }
    [MenuItem("Tools/Little Prince/Level01/Run Play Checks")]
    static void Run() { SessionState.SetBool("lp.level01.checks", true); Level01Builder.Play(); }
}
