using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level02;

public static class Level02StonePitBuilder
{
    const string Root = "Assets/Levels/Level02";
    public const float NearLip = 27, FarLip = 48, StoneWidth = 6.5f;

    [MenuItem("Tools/Little Prince/Level02/Refine Cooperative Stone Pit")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<LittlePrince.Level01.Level01Session>();
        if (session == null || session.segments.Length != 5 || !session.gameObject.scene.path.EndsWith("Level02.unity"))
            throw new InvalidOperationException("Open the Level02 desert journey first.");
        string path = Root + "/Segments/Journey_02_Stone.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try { Configure(prefab.transform); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        Level02CliffEdges.Apply();
        var ui = AssetDatabase.LoadAssetAtPath<LittlePrince.UI.LevelUIConfig>(Root + "/Data/Level02JourneyUI.asset");
        ui.sectionHints[1] = "Push the stone into the pit together. Climb onto it. Prince: hold jump to glide. Fox: double-jump to the far bank.";
        EditorUtility.SetDirty(ui); AssetDatabase.SaveAssets();
    }

    public static void Configure(Transform room)
    {
        var old = room.Find("Terrain · high far ledge");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var banks = room.GetComponentsInChildren<BoxCollider2D>(true).Where(b => b.name == "Sandstone ground").OrderBy(b => b.offset.x).ToArray();
        banks[1].size = new Vector2(60 - FarLip, 4);
        banks[1].offset = new Vector2((60 + FarLip) * .5f, -2);
        var quicksand = room.GetComponentInChildren<DesertQuicksand>();
        quicksand.transform.localPosition = new Vector3((NearLip + FarLip) * .5f, -3, 0);
        quicksand.GetComponent<BoxCollider2D>().size = new Vector2(FarLip - NearLip, 1);
        var puzzle = room.GetComponent<DesertCooperativeStone>();
        var stone = puzzle.stone.GetComponent<BoxCollider2D>();
        stone.size = new Vector2(StoneWidth, stone.size.y);
        puzzle.stone.transform.localPosition = new Vector3(22.5f, 0, 0);
        puzzle.pitLeft = puzzle.destinationX = NearLip + StoneWidth * .5f;
        var art = puzzle.stone.GetComponentInChildren<SpriteRenderer>();
        var scale = art.transform.localScale; scale.x = StoneWidth / art.sprite.bounds.size.x; art.transform.localScale = scale;
        var mound = room.Find("Sand at the bottom of the pit").GetComponent<SpriteRenderer>();
        mound.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Journey/SandMound.png");
        mound.transform.localPosition = new Vector3((NearLip + FarLip) * .5f, -3.65f, 0);
        scale = mound.transform.localScale; scale.x = (FarLip - NearLip) / mound.sprite.bounds.size.x; mound.transform.localScale = scale;
        Level02PitSandDepth.Configure(room);
        var dressing = room.Find("Stone pit shoreline dressing");
        if (dressing != null) UnityEngine.Object.DestroyImmediate(dressing.gameObject);
    }
}
