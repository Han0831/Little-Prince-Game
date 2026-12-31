using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;

// Reuses the painted sandstone. Only rendering meshes change;
// the physical lips, puzzle platforms and playable gaps remain where they were authored.
public static class Level02CliffEdges
{
    const string Root = "Assets/Levels/Level02";
    const string Details = "Cliff edge details";
    static readonly float[] Depths = { 0, .3f, .75f, 1.35f, 2.1f, 3, 4.2f, 5.5f, 7, 8.8f, 11, 13.7f, 17, 22, 29, 40.5f };
    static readonly float[] Offsets = { 0, 0, -.12f, .2f, -.18f, -.5f, -.12f, .3f, -.32f, .08f, -.38f, .24f, -.2f, .1f, -.28f, -.1f };
    struct Span { public float left, right; }

    [MenuItem("Tools/Little Prince/Level02/Shape Natural Cliff Edges")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if (session == null || session.segments.Length != 5 || !session.gameObject.scene.path.EndsWith("Level02.unity"))
            throw new InvalidOperationException("Open the Level02 desert journey first.");
        var spans = session.segments.SelectMany(s => s.GetComponentsInChildren<BoxCollider2D>(true))
            .Where(b => b.name == "Sandstone ground")
            .Select(b => new Span { left = b.bounds.min.x, right = b.bounds.max.x }).ToArray();
        var ground = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Data/DesertUnifiedGround.mat");
        var bevel = GetMaterial("DesertCliffEdge", ground.shader, ground.mainTexture);
        bevel.SetColor("_Color", new Color(.85f, .80f, .72f, 1)); EditorUtility.SetDirty(bevel);
        var rubble = GetMaterial("DesertCliffRubble", Shader.Find("Sprites/Default"),
            AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Source/FloatingPlatform.png"));
        // Deep pit details reuse these source fragments; walking paths stay clear.
        RubbleMeshes((Texture2D)rubble.mainTexture);
        int exposed = 0;
        for (int segment = 0; segment < session.segments.Length; segment++)
        {
            string path = AssetDatabase.GetAssetPath(session.segmentPrefabs[segment]);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int index = 0;
                foreach (var collider in prefab.GetComponentsInChildren<BoxCollider2D>(true).Where(b => b.name == "Sandstone ground"))
                {
                    var visual = collider.transform.Find("Unified sandstone");
                    if (visual == null) continue;
                    float worldOffset = session.segments[segment].transform.position.x;
                    float left = collider.offset.x - collider.size.x * .5f;
                    float right = collider.offset.x + collider.size.x * .5f;
                    bool Covered(float edge) => spans.Any(s => s.left < edge - .05f && s.right > edge + .05f);
                    bool leftExposed = !Covered(worldOffset + left), rightExposed = !Covered(worldOffset + right);
                    var previous = collider.transform.Find(Details);
                    if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                    var detailRoot = new GameObject(Details).transform; detailRoot.SetParent(collider.transform, false);
                    string key = "Cliff_" + segment + "_" + index++;
                    Shape(visual, detailRoot, key, left, right, .5f, -40, leftExposed, rightExposed, ground, bevel, segment);
                    if (leftExposed) exposed++;
                    if (rightExposed) exposed++;
                }
                // The two bridge piers previously ended in equally straight rectangular cuts.
                foreach (var visual in prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Bridge pier rock")).ToArray())
                {
                    // Authored pier footprint from Level02WindStorm; never infer it from an
                    // already weathered mesh, which would accumulate changes on every pass.
                    float left = visual.name.EndsWith("L") ? 25.5f : 39.1f;
                    var old = visual.transform.parent.Find(Details + " " + visual.name);
                    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                    var details = new GameObject(Details + " " + visual.name).transform; details.SetParent(visual.transform.parent, false);
                    Shape(visual.transform, details, "Cliff_Pier_" + visual.name.Last(), left,
                        left + 3.4f, -3.35f, -40, true, true, ground, bevel, segment + 7);
                    PierCrown(details, "Cliff_Pier_" + visual.name.Last() + "_Crown", left, ground);
                }
                if (prefab.GetComponent<LittlePrince.Level02.DesertWindBridge>() != null)
                    Level02WindFoundation.Configure(prefab.transform);
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Rounded sandstone contours saved: " + exposed + " exposed ground sides. Collider spans unchanged.");
    }

    static void Shape(Transform visual, Transform details, string key, float left, float right, float top, float bottom,
        bool leftExposed, bool rightExposed, Material ground, Material bevel, int seed)
    {
        // Local mesh coordinates follow the parent, so moving/respawning a segment retains its silhouette.
        var leftEdge = Profile(left, top, bottom, -1, leftExposed, seed);
        var rightEdge = Profile(right, top, bottom, 1, rightExposed, seed + 3);
        var vertices = new List<Vector3>(); var indices = new List<int>();
        for (int i = 0; i < leftEdge.Length; i++) { vertices.Add(leftEdge[i]); vertices.Add(rightEdge[i]); }
        for (int i = 0; i < leftEdge.Length - 1; i++)
        { int a = i * 2; indices.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one;
        visual.GetComponent<MeshFilter>().sharedMesh = SaveMesh(key, vertices, indices);
        visual.GetComponent<MeshRenderer>().sharedMaterial = ground;
        if (leftExposed) Bevel(details, key + "L", leftEdge, 1, bevel);
        if (rightExposed) Bevel(details, key + "R", rightEdge, -1, bevel);
    }

    static Vector3[] Profile(float x, float top, float bottom, int direction, bool exposed, int seed)
    {
        var points = new List<Vector3>();
        float baseY = Mathf.Min(0, top - .5f);
        for (int i = 0; i < Depths.Length - 1; i++)
        {
            float irregularity = i < 2 ? 1 : 1 + .1f * Mathf.Sin(seed * 1.73f + i * 2.21f);
            float y = i == 0 ? top : baseY - Depths[i] * irregularity;
            if (y <= bottom) break;
            float offset = exposed ? Offsets[i] * .55f * (1 + .12f * (seed % 4)) : 0;
            points.Add(new Vector3(x + direction * offset, y, 0));
        }
        points.Add(new Vector3(x + (exposed ? direction * -.1f : 0), bottom, 0));
        return RoundCorners(points);
    }

    static Vector3[] RoundCorners(List<Vector3> points)
    {
        var rounded = new List<Vector3> { points[0] };
        for (int i = 1; i < points.Count - 1; i++)
        {
            var corner = points[i];
            var entry = Vector3.Lerp(corner, points[i - 1], .27f);
            var exit = Vector3.Lerp(corner, points[i + 1], .27f);
            rounded.Add(entry);
            for (int step = 1; step <= 5; step++)
            {
                float t = step / 5f, s = 1 - t;
                rounded.Add(s * s * entry + 2 * s * t * corner + t * t * exit);
            }
        }
        rounded.Add(points[points.Count - 1]);
        return rounded.ToArray();
    }

    static void Bevel(Transform parent, string key, Vector3[] edge, int inward, Material material)
    {
        var vertices = new List<Vector3>(); var triangles = new List<int>();
        for (int i = 0; i < edge.Length; i++)
        {
            var p = edge[i]; vertices.Add(p);
            float width = i == 0 ? 0 : .09f + .025f * Mathf.Sin(p.y * 1.15f);
            vertices.Add(p + Vector3.right * inward * width);
            if (i > 0) { int a = (i - 1) * 2; triangles.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
        }
        var obj = new GameObject("Weathered side face"); obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = SaveMesh(key + "_Bevel", vertices, triangles);
        var r = obj.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.sortingOrder = 1;
    }

    static Mesh SaveMesh(string name, List<Vector3> vertices, List<int> triangles, Vector2[] uv = null)
    {
        string path = Root + "/Data/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear(); mesh.name = name; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
        if (uv != null) mesh.uv = uv;
        mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); return mesh;
    }

    static void PierCrown(Transform parent, string key, float left, Material material)
    {
        // Broken upper stones sit under the wooden feet instead of exposing a horizontal cut.
        var vertices = new List<Vector3> {
            new Vector3(left, -3.35f), new Vector3(left + .38f, -2.98f),
            new Vector3(left + .93f, -2.64f), new Vector3(left + 1.44f, -2.72f),
            new Vector3(left + 2.05f, -2.53f), new Vector3(left + 2.72f, -2.9f),
            new Vector3(left + 3.4f, -3.35f), new Vector3(left + 1.7f, -3.8f) };
        var triangles = new List<int>();
        for (int i = 0; i < 6; i++) triangles.AddRange(new[] { 7, i, i + 1 });
        var obj = new GameObject("Broken stone crown"); obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = SaveMesh(key, vertices, triangles);
        var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 1;
    }

    static Material GetMaterial(string name, Shader shader, Texture texture)
    {
        string path = Root + "/Data/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.mainTexture = texture; EditorUtility.SetDirty(material); return material;
    }

    static Mesh[] RubbleMeshes(Texture2D texture)
    {
        // Isolated painted pebbles below the existing floating-platform artwork (top-left pixel coordinates).
        var boxes = new[] { new Rect(73, 123, 30, 31), new Rect(156, 103, 30, 26), new Rect(1024, 120, 27, 31) };
        return boxes.Select((r, i) =>
        {
            float u0 = r.xMin / texture.width, u1 = r.xMax / texture.width;
            float v0 = 1 - r.yMax / texture.height, v1 = 1 - r.yMin / texture.height;
            return SaveMesh("CliffPebble_" + i, new List<Vector3> { new Vector3(-.5f, 0), new Vector3(.5f, 0), new Vector3(-.5f, 1), new Vector3(.5f, 1) },
                new List<int> { 0, 2, 1, 2, 3, 1 }, new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u0,v1), new Vector2(u1,v1) });
        }).ToArray();
    }

}
