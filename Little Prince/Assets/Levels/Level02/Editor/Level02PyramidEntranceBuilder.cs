using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LittlePrince.Level01;
using LittlePrince.Level02;

public static class Level02PyramidEntranceBuilder
{
    const string Root = "Assets/Levels/Level02";

    [MenuItem("Tools/Little Prince/Level02/Apply Pyramid Entrance")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if (session == null || session.segments.Length != 5 || session.segments[4].GetComponent<DesertSundial>() == null)
            throw new InvalidOperationException("Open the Level02 desert journey first.");
        string path = Root + "/Segments/Journey_05_Sundials.prefab";
        var contents = PrefabUtility.LoadPrefabContents(path);
        try { Configure(contents.transform); PrefabUtility.SaveAsPrefabAsset(contents, path); }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        ConfigureEnding(session);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        EditorSceneManager.SaveScene(session.gameObject.scene);
    }

    public static void ConfigureEnding(Level01Session session)
    {
        // Both travellers must be behind the near wall before the story locks movement.
        session.storyFocus.position = session.segments[4].transform.TransformPoint(new Vector3(45.5f, .8f, 0));
        session.meetingRadius = .5f;
        EditorUtility.SetDirty(session.storyFocus);
        EditorUtility.SetDirty(session);
    }

    public static void Configure(Transform room)
    {
        var gate = room.Find("Sundial gate");
        if (gate != null) UnityEngine.Object.DestroyImmediate(gate.gameObject);
        var pyramid = room.Find("Pyramid entrance").GetComponent<SpriteRenderer>();
        foreach (var name in new[] { "Pyramid near wall", "Pyramid interior", "Pyramid threshold", "Pyramid interior floor" })
        {
            var old = pyramid.transform.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var sprite = pyramid.sprite;
        var bounds = sprite.bounds;
        var rect = sprite.rect;
        var texture = sprite.texture;
        // Reuse the original pixels and UVs: no replacement door art and no alpha fading of actors.
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Data/PyramidNearWall.asset");
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, Root + "/Data/PyramidNearWall.asset"); }
        mesh.Clear(); mesh.name = "Pyramid near-side stones";
        float split = bounds.center.x;
        mesh.vertices = new[] { new Vector3(split, bounds.min.y), new Vector3(bounds.max.x, bounds.min.y), new Vector3(split, bounds.max.y), new Vector3(bounds.max.x, bounds.max.y) };
        float u = rect.center.x / texture.width, right = rect.xMax / texture.width;
        float bottom = rect.yMin / texture.height, top = rect.yMax / texture.height;
        mesh.uv = new[] { new Vector2(u, bottom), new Vector2(right, bottom), new Vector2(u, top), new Vector2(right, top) };
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 }; mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var material = Material("PyramidNearWall", texture, Color.white);
        var front = new GameObject("Pyramid near wall"); front.transform.SetParent(pyramid.transform, false);
        front.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = front.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Player"; renderer.sortingOrder = 60;
        // Fill the transparent portal with interior shadow, behind both characters and all stonework.
        var interior = GameObject.CreatePrimitive(PrimitiveType.Quad); interior.name = "Pyramid interior";
        UnityEngine.Object.DestroyImmediate(interior.GetComponent<MeshCollider>());
        interior.transform.SetParent(pyramid.transform, false);
        interior.transform.localPosition = new Vector3(0, 1.6f / pyramid.transform.localScale.y, 0);
        interior.transform.localScale = new Vector3(1.7f / pyramid.transform.localScale.x, 3.2f / pyramid.transform.localScale.y, 1);
        var shadow = interior.GetComponent<MeshRenderer>(); shadow.sharedMaterial = Material("PyramidInterior", Texture2D.whiteTexture, new Color(.12f, .075f, .045f, 1)); shadow.sortingOrder = 1;
        // Animation pixels extend slightly below the physics feet. The near-side ground also
        // occludes those pixels, using the same world-aligned sand texture as the existing floor.
        var floor = GameObject.CreatePrimitive(PrimitiveType.Quad); floor.name = "Pyramid interior floor";
        UnityEngine.Object.DestroyImmediate(floor.GetComponent<MeshCollider>());
        floor.transform.SetParent(pyramid.transform, false);
        floor.transform.localPosition = new Vector3(2 / pyramid.transform.localScale.x, -.15f / pyramid.transform.localScale.y, 0);
        floor.transform.localScale = new Vector3(2.6f / pyramid.transform.localScale.x, .3f / pyramid.transform.localScale.y, 1);
        var floorRenderer = floor.GetComponent<MeshRenderer>();
        floorRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Data/DesertUnifiedGround.mat");
        floorRenderer.sortingLayerName = "Player"; floorRenderer.sortingOrder = 61;
        var threshold = new GameObject("Pyramid threshold"); threshold.layer = 6; threshold.transform.SetParent(pyramid.transform, false);
        var box = threshold.AddComponent<BoxCollider2D>();
        box.size = new Vector2(.2f / pyramid.transform.localScale.x, 9 / pyramid.transform.localScale.y);
        box.offset = new Vector2(-.5f / pyramid.transform.localScale.x, 4.5f / pyramid.transform.localScale.y);
        var entrance = room.GetComponent<DesertPyramidEntrance>();
        if (entrance == null) entrance = room.gameObject.AddComponent<DesertPyramidEntrance>();
        entrance.sundials = room.GetComponent<DesertSundial>(); entrance.threshold = box;
        // Keep an early arrival inside the pyramid while waiting for their partner.
        var boundary = room.Find("Journey end boundary");
        if (boundary != null) boundary.localPosition = new Vector3(46.5f, 0, 0);
        Level02PyramidSurroundings.Configure(room);
    }

    static Material Material(string name, Texture texture, Color color)
    {
        string path = Root + "/Data/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(material, path); }
        material.mainTexture = texture; material.color = color; EditorUtility.SetDirty(material); return material;
    }
}
