using System;
using UnityEditor;
using UnityEngine;

// Dresses the pyramid with the existing painted sand while keeping the approach clear.
public static class Level02PyramidSurroundings
{
    const string Root = "Assets/Levels/Level02";
    const string Group = "Pyramid surroundings";

    [MenuItem("Tools/Little Prince/Level02/Dress Pyramid Surroundings")]
    public static void Apply() => Level02PyramidEntranceBuilder.Apply();

    public static void Configure(Transform room)
    {
        var previous = room.Find(Group);
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject(Group).transform; root.SetParent(room, false);
        var sand = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Journey/SandMoundGround.png");
        if (sand == null) throw new InvalidOperationException("Missing existing desert scenery assets.");

        // Keep the broad rear dunes, leaving the pyramid approach free of small sand piles.
        Dune(root, sand, "Western wind-shaped dune", 36.8f, -.13f, 7.6f, 1.35f, false, false);
        Dune(root, sand, "Sand bank behind east shoulder", 49.5f, -.13f, 9.2f, 1.85f, true, false);
    }

    static void Dune(Transform parent, Sprite sprite, string name, float x, float y, float width, float height, bool flip, bool foreground)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(x, y, 0);
        obj.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1);
        var renderer = obj.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.flipX = flip;
        renderer.sortingOrder = foreground ? 3 : 1;
    }
}
