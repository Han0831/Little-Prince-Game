using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Level02PitSandDepth
{
    const string Root = "Assets/Levels/Level02";
    const string Fill = "Sand continuing below the pit";

    public static Material SurfaceMaterial()
    {
        string path = Root + "/Data/DesertSandSurface.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("LittlePrince/DesertSandSurface"));
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    [MenuItem("Tools/Little Prince/Level02/Extend Pit Sand Downward")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        string path = Root + "/Segments/Journey_02_Stone.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try { Configure(prefab.transform); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
    }

    public static void Configure(Transform room)
    {
        var mound = room.Find("Sand at the bottom of the pit");
        if (mound == null) throw new InvalidOperationException("Missing stone-pit sand mound.");
        var reference = mound.GetComponent<SpriteRenderer>();
        reference.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Journey/SandMound.png");
        var shader = Shader.Find("LittlePrince/DesertPitSand");
        if (shader == null) throw new InvalidOperationException("Missing pit sand shader.");
        string materialPath = Root + "/Data/DesertPitSand.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
        material.mainTexture = mound.GetComponent<SpriteRenderer>().sprite.texture;
        EditorUtility.SetDirty(material);
        var fill = room.Find(Fill);
        if (fill == null)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Quad); obj.name = Fill;
            UnityEngine.Object.DestroyImmediate(obj.GetComponent<MeshCollider>());
            fill = obj.transform; fill.SetParent(room, false);
        }
        // Match the original upper silhouette, then continue below the transparent foot.
        var bounds = reference.sprite.bounds;
        Vector3 lower = room.InverseTransformPoint(mound.TransformPoint(bounds.min)), upper = room.InverseTransformPoint(mound.TransformPoint(bounds.max));
        float bottom = -40, width = upper.x - lower.x + 2.6f;
        float left = mound.localPosition.x - width * .5f, right = left + width;
        float u0 = (left - lower.x) / (upper.x - lower.x), u1 = (right - lower.x) / (upper.x - lower.x);
        float v0 = (bottom - lower.y) / (upper.y - lower.y);
        string meshPath = Root + "/Data/DesertPitSandDepth.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, meshPath); }
        mesh.Clear(); mesh.name = "Continuous pit sand";
        mesh.vertices = new[] { new Vector3(left,bottom), new Vector3(right,bottom), new Vector3(left,upper.y), new Vector3(right,upper.y) };
        mesh.uv = new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u0,1), new Vector2(u1,1) };
        mesh.triangles = new[] { 0,2,1,2,3,1 }; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        fill.localPosition = Vector3.zero; fill.localScale = Vector3.one;
        fill.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = fill.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.sortingOrder = -1;
        FitSurfaceToStone(room, reference, lower, upper, material);
        BuriedDetails(room, lower, upper);
        reference.enabled = false;
    }

    static void BuriedDetails(Transform room, Vector3 lower, Vector3 upper)
    {
        const string Name = "Buried details in deep sand";
        var previous = room.Find(Name);
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = new GameObject(Name).transform; root.SetParent(room, false);
        string materialPath = Root + "/Data/DesertBuriedPebbles.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        var shader = Shader.Find("LittlePrince/DesertBuriedSand");
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
        material.shader = shader;
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Data/DesertCliffRubble.mat").mainTexture;
        material.SetFloat("_Strength", .9f); EditorUtility.SetDirty(material);
        var meshes = new Mesh[3];
        for (int i = 0; i < meshes.Length; i++)
        {
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Data/CliffPebble_" + i + ".asset");
            string path = Root + "/Data/BuriedSandPebble_" + i + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            var vertices = source.vertices;
            for (int v = 0; v < vertices.Length; v++) vertices[v].y *= .5f;
            var uv = source.uv;
            uv[0] = Vector2.Lerp(uv[0], uv[2], .5f); uv[1] = Vector2.Lerp(uv[1], uv[3], .5f);
            mesh.Clear(); mesh.name = "Partly buried painted pebble " + i;
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = source.triangles;
            mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); meshes[i] = mesh;
        }
        var random = new System.Random(37114);
        for (int cluster = 0; cluster < 8; cluster++)
        {
            float center = Mathf.Lerp(lower.x + 1.8f, upper.x - 1.8f, (float)random.NextDouble());
            float depth = lower.y - .7f - cluster * 4;
            for (int fragment = 0; fragment < 3; fragment++)
            {
                var obj = new GameObject("Sand-softened fragment " + cluster + " " + fragment); obj.transform.SetParent(root, false);
                float x = center + ((float)random.NextDouble() - .5f) * 1.4f;
                float y = depth + ((float)random.NextDouble() - .5f) * .7f;
                obj.transform.localPosition = new Vector3(x, y, 0);
                float size = .12f + (float)random.NextDouble() * .2f;
                obj.transform.localScale = new Vector3(size * (1 + .3f * (float)random.NextDouble()), size, 1);
                obj.transform.localRotation = Quaternion.Euler(0, 0, -14 + (float)random.NextDouble() * 28);
                obj.AddComponent<MeshFilter>().sharedMesh = meshes[fragment];
                var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 0;
            }
        }
    }

    static void FitSurfaceToStone(Transform room, SpriteRenderer reference, Vector3 lower, Vector3 upper, Material material)
    {
        const int Columns = 160, Rows = 12;
        var image = new Texture2D(2, 2);
        image.LoadImage(System.IO.File.ReadAllBytes(Root + "/Art/Journey/SandMound.png"));
        var pixels = image.GetPixels32();
        var puzzle = room.GetComponent<LittlePrince.Level02.DesertCooperativeStone>();
        float half = puzzle != null ? puzzle.stone.GetComponent<BoxCollider2D>().size.x * .5f : 0;
        float center = puzzle != null ? puzzle.destinationX : 0;
        float contactY = puzzle != null ? puzzle.settledBottomY + .045f : lower.y;
        var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
        for (int column = 0; column <= Columns; column++)
        {
            float u = column / (float)Columns;
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (image.width - 1)), 0, image.width - 1);
            int top = image.height - 1;
            while (top > 0 && pixels[top * image.width + x].a < 128) top--;
            float v = top / (float)(image.height - 1);
            float worldX = Mathf.Lerp(lower.x, upper.x, u);
            float originalY = Mathf.Lerp(lower.y, upper.y, v);
            float weight = puzzle == null ? 0 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(half, half + 1.2f, Mathf.Abs(worldX - center)));
            float surfaceY = Mathf.Max(originalY, Mathf.Lerp(originalY, contactY, weight));
            for (int row = 0; row <= Rows; row++)
            {
                float t = row / (float)Rows;
                vertices.Add(new Vector3(worldX, Mathf.Lerp(lower.y, surfaceY, t), 0));
                uv.Add(new Vector2(u, Mathf.Lerp(0, v, t)));
                if (column < Columns && row < Rows)
                {
                    int a = column * (Rows + 1) + row, b = a + Rows + 1;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            }
        }
        UnityEngine.Object.DestroyImmediate(image);
        string path = Root + "/Data/StonePitSandSurface.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear(); mesh.name = "Sand supporting the settled stone";
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        var surface = room.Find("Sand supporting the stone");
        if (surface == null)
        {
            var obj = new GameObject("Sand supporting the stone", typeof(MeshFilter), typeof(MeshRenderer));
            surface = obj.transform; surface.SetParent(room, false);
        }
        surface.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = surface.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 9;
    }
}
