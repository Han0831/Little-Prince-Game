using System;
using UnityEditor;
using UnityEngine;

// Installs the AI-painted continuous rock mass below the existing gameplay platforms.
public static class Level02WindFoundation
{
    const string Root = "Assets/Levels/Level02";
    public const string BankArtPath = Root + "/Art/Journey/WindBlendedBanks.png";
    public const string IntegratedArtPath = Root + "/Art/Journey/WindIntegratedRock.png";
    public static string ArtPath => System.IO.File.Exists(BankArtPath) ? BankArtPath
        : System.IO.File.Exists(IntegratedArtPath) ? IntegratedArtPath : Root + "/Art/Journey/WindConnectedBedrockV2.png";
    public static bool HasBankArtwork => AssetDatabase.LoadAssetAtPath<Sprite>(BankArtPath) != null;
    public static bool HasIntegratedArtwork => HasBankArtwork || AssetDatabase.LoadAssetAtPath<Sprite>(IntegratedArtPath) != null;
    const string Group = "Connected wind bedrock";
    public const float Width = 22, CenterX = 33.5f, Bottom = -10.25f;

    [MenuItem("Tools/Little Prince/Level02/Connect Windmill Rock Foundations")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        if (importer == null) throw new InvalidOperationException("Missing generated wind foundation art.");
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100; importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, 0);
        settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); importer.SaveAndReimport();
        AssetDatabase.ImportAsset(Root + "/Art/WindFoundationDepth.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(Root + "/Art/WindFoundationSurface.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(Root + "/Art/WindBridgeFootings.shader", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(Root + "/Art/WindPostGroundContact.shader", ImportAssetOptions.ForceUpdate);
        string path = Root + "/Segments/Journey_04_Wind.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try { Configure(prefab.transform); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        AssetDatabase.SaveAssets();
    }

    public static void Configure(Transform room)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (sprite == null) return;
        foreach (var name in new[] { "Bridge pier rock L", "Bridge pier rock R",
            "Cliff edge details Bridge pier rock L", "Cliff edge details Bridge pier rock R", "Terrain · far high bank", Group })
        {
            var old = room.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var root = new GameObject(Group).transform; root.SetParent(room, false);
        string surfacePath = Root + "/Data/WindFoundationSurface.mat";
        var surface = AssetDatabase.LoadAssetAtPath<Material>(surfacePath);
        if (surface == null) { surface = new Material(Shader.Find("LittlePrince/WindFoundationSurface")); AssetDatabase.CreateAsset(surface, surfacePath); }
        surface.mainTexture = sprite.texture; surface.SetFloat("_GradeStrength", HasIntegratedArtwork ? 0 : 1); EditorUtility.SetDirty(surface);
        surface.SetFloat("_BankBlend", HasBankArtwork ? 1 : 0);
        var upper = new GameObject("AI-painted shared sandstone foundation"); upper.transform.SetParent(root, false);
        upper.transform.localPosition = new Vector3(CenterX, Bottom, 0);
        if (HasIntegratedArtwork)
        {
            upper.AddComponent<MeshFilter>().sharedMesh = FitIntegratedContacts();
            var renderer = upper.AddComponent<MeshRenderer>(); renderer.sharedMaterial = surface; renderer.sortingOrder = HasBankArtwork ? 2 : -1;
        }
        else
        {
            float scale = Width / sprite.bounds.size.x; upper.transform.localScale = new Vector3(scale, scale, 1);
            var renderer = upper.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = -1; renderer.sharedMaterial = surface;
        }
        // The generated lower edge is solid across the canvas. Continue it beyond the widest camera.
        string materialPath = Root + "/Data/WindFoundationDepth.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) { material = new Material(Shader.Find("LittlePrince/WindFoundationDepth")); AssetDatabase.CreateAsset(material, materialPath); }
        material.mainTexture = sprite.texture; material.SetFloat("_GradeStrength", HasIntegratedArtwork ? 0 : 1); EditorUtility.SetDirty(material);
        var lower = GameObject.CreatePrimitive(PrimitiveType.Quad); lower.name = "Connected bedrock continuing below view";
        UnityEngine.Object.DestroyImmediate(lower.GetComponent<MeshCollider>()); lower.transform.SetParent(root, false);
        const float floor = -40;
        lower.transform.localPosition = new Vector3(CenterX, (Bottom + floor) * .5f, 0);
        lower.transform.localScale = new Vector3(Width, Bottom - floor, 1);
        var fill = lower.GetComponent<MeshRenderer>(); fill.sharedMaterial = material; fill.sortingOrder = -1;
        Level02WindPillar.Configure(room);
        ConfigureBridgeFootings(room);
        if (HasBankArtwork) ConfigurePostGroundContact(root, upper, sprite.texture);
    }

    static void ConfigureBridgeFootings(Transform room)
    {
        var art = room.Find("Cloth bridge/ClothBridge");
        if (art == null) return;
        var renderer = art.GetComponent<SpriteRenderer>();
        string path = Root + "/Data/WindBridgeFootings.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("LittlePrince/WindBridgeFootings")); AssetDatabase.CreateAsset(material, path); }
        material.mainTexture = renderer.sprite.texture; EditorUtility.SetDirty(material);
        material.SetFloat("_GeologyOnly", 0); material.SetFloat("_FootingVisibility", HasIntegratedArtwork ? 0 : 1);
        material.SetFloat("_PostRootShade", HasBankArtwork ? 1 : 0);
        renderer.sharedMaterial = material;
    }

    static void ConfigurePostGroundContact(Transform root, GameObject upper, Texture2D texture)
    {
        // The same painted rock overlaps the timber toes in front, so the posts
        // read as buried anchors rather than flat-ended sprites resting on top.
        string path = Root + "/Data/WindPostGroundContact.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("LittlePrince/WindPostGroundContact"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.mainTexture = texture;
        material.SetVector("_LeftFoot", new Vector4(26.65f - CenterX, -.98f - Bottom, .43f, .12f));
        material.SetVector("_RightFoot", new Vector4(32.4f - CenterX, -1.08f - Bottom, .43f, .14f));
        EditorUtility.SetDirty(material);
        var contact = new GameObject("Ground overlapping bridge post roots");
        contact.transform.SetParent(root, false); contact.transform.localPosition = upper.transform.localPosition;
        contact.AddComponent<MeshFilter>().sharedMesh = upper.GetComponent<MeshFilter>().sharedMesh;
        var renderer = contact.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 6;
    }

    static Mesh FitIntegratedContacts()
    {
        var image = new Texture2D(2, 2); image.LoadImage(System.IO.File.ReadAllBytes(ArtPath));
        var pixels = image.GetPixels32();
        float Surface(float x)
        {
            int px = Mathf.Clamp(Mathf.RoundToInt(((x - CenterX) / Width + .5f) * (image.width - 1)), 0, image.width - 1);
            int py = image.height - 1; while (py > 0 && pixels[py * image.width + px].a < 128) py--;
            return Bottom + (py + .5f) / image.height * 12;
        }
        bool bankArtwork = HasBankArtwork;
        float leftContact = bankArtwork ? 26.65f : 27.2f;
        float leftLift = Mathf.Max(0, (bankArtwork ? -.98f : -.95f) - Surface(leftContact));
        float rightLift = Mathf.Max(0, -.95f - Surface(32.8f));
        const int Columns = 128, Rows = 80;
        var vertices = new Vector3[(Columns + 1) * (Rows + 1)]; var uv = new Vector2[vertices.Length];
        var triangles = new int[Columns * Rows * 6]; int index = 0;
        for (int x = 0; x <= Columns; x++) for (int y = 0; y <= Rows; y++)
        {
            float u = x / (float)Columns, v = y / (float)Rows;
            float roomX = CenterX + (u - .5f) * Width, roomY = Bottom + v * 12;
            float west = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(roomX - leftContact) / (bankArtwork ? .85f : 1.8f));
            if (bankArtwork) west *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(25.95f, 26.35f, roomX));
            float east = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(roomX - 32.8f) / .75f);
            float lift = leftLift * west * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-5f, bankArtwork ? -1.8f : -2.1f, roomY));
            lift += rightLift * east * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-4f, -1.4f, roomY))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1f, -.6f, roomY)));
            if (bankArtwork)
            {
                // Keep the painted bank lips at the authored walking level. The
                // rounding continues underneath, without moving either collider.
                float bank = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(26f, 26.35f, roomX));
                bank += Mathf.SmoothStep(0, 1, Mathf.InverseLerp(41.7f, 42f, roomX));
                float top = Surface(roomX);
                lift += Mathf.Max(0, -.025f - top) * Mathf.Clamp01(bank)
                    * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-2.4f, -.5f, roomY));
            }
            int i = x * (Rows + 1) + y;
            vertices[i] = new Vector3((u - .5f) * Width, v * 12 + lift, 0); uv[i] = new Vector2(u, v);
            if (x < Columns && y < Rows)
            {
                int next = i + Rows + 1;
                triangles[index++] = i; triangles[index++] = i + 1; triangles[index++] = next;
                triangles[index++] = i + 1; triangles[index++] = next + 1; triangles[index++] = next;
            }
        }
        UnityEngine.Object.DestroyImmediate(image);
        string path = Root + "/Data/WindIntegratedRockMesh.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear(); mesh.name = "Unified rock fitted to original bridge contacts";
        mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        return mesh;
    }
}
