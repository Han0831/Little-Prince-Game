using System;
using UnityEditor;
using UnityEngine;

// Fits the generated column art to the existing landing ledge; physics stays authored.
public static class Level02WindPillar
{
    const string Root = "Assets/Levels/Level02";
    public const string ArtPath = Root + "/Art/Journey/WindCentralPillar.png";
    const string Visual = "AI-painted central sandstone pillar";

    [MenuItem("Tools/Little Prince/Level02/Replace Windmill Central Pillar")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        if (Level02WindFoundation.HasIntegratedArtwork)
        {
            Level02WindFoundation.Apply();
            return;
        }
        AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        if (importer == null) throw new InvalidOperationException("Missing generated central pillar art.");
        importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048; importer.SaveAndReimport();
        string path = Root + "/Segments/Journey_04_Wind.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try { Configure(root.transform); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    public static void Configure(Transform room)
    {
        var pillar = room.Find("Terrain · storm pillar");
        if (pillar == null) return;
        if (Level02WindFoundation.HasIntegratedArtwork)
        {
            foreach (var old in pillar.GetComponentsInChildren<SpriteRenderer>(true)) old.enabled = false;
            var separate = pillar.Find(Visual);
            if (separate != null) UnityEngine.Object.DestroyImmediate(separate.gameObject);
            return;
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath);
        if (texture == null) return;
        var box = pillar.GetComponent<BoxCollider2D>();
        var image = new Texture2D(2, 2); image.LoadImage(System.IO.File.ReadAllBytes(ArtPath));
        var pixels = image.GetPixels32();
        int minX = image.width, maxX = 0, minY = image.height, maxY = 0;
        for (int y = 0; y < image.height; y++) for (int x = 0; x < image.width; x++)
            if (pixels[y * image.width + x].a > 128)
            { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        if (maxX <= minX || maxY <= minY) throw new InvalidOperationException("Generated pillar has no opaque body.");

        var foundation = new Texture2D(2, 2);
        foundation.LoadImage(System.IO.File.ReadAllBytes(Level02WindFoundation.ArtPath));
        var foundationPixels = foundation.GetPixels32();
        const int Columns = 24, Rows = 48;
        float scale = box.size.x / (maxX - minX + 1);
        float top = box.offset.y + box.size.y * .5f + .025f;
        float bottom = top - (maxY - minY + 1) * scale;
        var vertices = new Vector3[(Columns + 1) * (Rows + 1)];
        var uv = new Vector2[vertices.Length]; var colors = new Color[vertices.Length];
        var triangles = new int[Columns * Rows * 6]; int triangle = 0;
        for (int column = 0; column <= Columns; column++)
        {
            float u = column / (float)Columns;
            int x = Mathf.RoundToInt(Mathf.Lerp(minX, maxX, u));
            float localX = box.offset.x + (u - .5f) * box.size.x;
            float roomX = pillar.localPosition.x + localX;
            float foundationU = (roomX - Level02WindFoundation.CenterX) / Level02WindFoundation.Width + .5f;
            int fx = Mathf.Clamp(Mathf.RoundToInt(foundationU * (foundation.width - 1)), 0, foundation.width - 1);
            int fy = foundation.height - 1;
            while (fy > 0 && foundationPixels[fy * foundation.width + fx].a < 128) fy--;
            float support = Level02WindFoundation.Bottom + (fy + .5f) * Level02WindFoundation.Width / foundation.width;
            // Embed the painted foot below the actual bedrock silhouette, including its
            // lower right shoulder. Keep the upper three quarters of the art unchanged.
            float buriedBottom = Mathf.Min(bottom, support - pillar.localPosition.y - .75f);
            for (int row = 0; row <= Rows; row++)
            {
                float t = row / (float)Rows; int i = column * (Rows + 1) + row;
                float y = Mathf.Lerp(bottom, top, t) + (buriedBottom - bottom) * (1 - Mathf.SmoothStep(0, 1, t / .24f));
                vertices[i] = new Vector3(localX, y, 0);
                // Preserve the generated silhouette and painted proportions instead of
                // stretching every opacity contour into a rectangular column.
                uv[i] = new Vector2((x + .5f) / image.width, (Mathf.Lerp(minY, maxY, t) + .5f) / image.height);
                float intoBedrock = support - pillar.localPosition.y - y;
                colors[i] = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .55f, intoBedrock)));
                if (column < Columns && row < Rows)
                {
                    int next = i + Rows + 1;
                    triangles[triangle++] = i; triangles[triangle++] = i + 1; triangles[triangle++] = next;
                    triangles[triangle++] = i + 1; triangles[triangle++] = next + 1; triangles[triangle++] = next;
                }
            }
        }
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(foundation);
        string meshPath = Root + "/Data/WindCentralPillarMesh.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, meshPath); }
        mesh.Clear(); mesh.name = "Generated pillar fitted to original landing ledge";
        mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.triangles = triangles;
        mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        foreach (var old in pillar.GetComponentsInChildren<SpriteRenderer>(true)) old.enabled = false;
        var previous = pillar.Find(Visual);
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var obj = new GameObject(Visual, typeof(MeshFilter), typeof(MeshRenderer)); obj.transform.SetParent(pillar, false);
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        string materialPath = Root + "/Data/WindCentralPillarSurface.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) { material = new Material(Shader.Find("LittlePrince/WindFoundationSurface")); AssetDatabase.CreateAsset(material, materialPath); }
        material.mainTexture = texture; EditorUtility.SetDirty(material);
        var renderer = obj.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 4;
    }
}
