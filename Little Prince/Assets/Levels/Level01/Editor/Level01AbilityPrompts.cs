using System;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;
using LittlePrince.UI;

// Replaces Level01's top hint banner with key bubbles where each ability is first needed.
public static class Level01AbilityPrompts
{
    const string Root = "Assets/Levels/Level01";

    [MenuItem("Tools/Little Prince/Level01/Add Ability Prompts")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        // Fox: from the start ground up to the high paw plate shelf (top at y 5.2).
        Add(Root + "/Segments/02_Fox_TripleJump.prefab", "Fox double jump prompt", CharacterRole.Fox,
            "Jump again in mid-air", new Vector2(15.5f, 3.8f), Rect.MinMaxRect(4, -3, 21, 4.4f));
        // Prince: on the high ledge (top at y 5, right edge x 34) before gliding to the far shelf.
        Add(Root + "/Segments/03_Prince_Glide.prefab", "Prince glide prompt", CharacterRole.Prince,
            "Jump, then hold to glide", new Vector2(32.5f, 7.6f), Rect.MinMaxRect(25.5f, 4.4f, 36, 9));

        var ui = AssetDatabase.LoadAssetAtPath<LevelUIConfig>(Root + "/Data/Level01UI.asset");
        for (int i = 0; i < ui.sectionHints.Length; i++) ui.sectionHints[i] = "";
        EditorUtility.SetDirty(ui);
        AssetDatabase.SaveAssets();
    }

    static void Add(string path, string name, CharacterRole role, string verb, Vector2 anchor, Rect area)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var old = root.transform.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            var prompt = obj.AddComponent<AbilityPrompt>();
            prompt.role = role; prompt.action = "Jump"; prompt.verb = verb; prompt.anchor = anchor; prompt.area = area;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
