using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;

// Fade along each column's painted foot, keeping upper artwork and all physics intact.
public static class Level02SandContact
{
    const string Root = "Assets/Levels/Level02";
    const string Masks = Root + "/Art/ContactMasks";
    const string Materials = Root + "/Data/ContactBlend";

    [MenuItem("Tools/Little Prince/Level02/Blend Mechanism Sand Feet")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if (session == null || !session.gameObject.scene.path.EndsWith("Level02.unity"))
            throw new InvalidOperationException("Open Level02 first.");
        int count = 0;
        foreach (var asset in session.segmentPrefabs)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string before = ColliderData(prefab);
                int changed = Configure(prefab.transform, true);
                if (before != ColliderData(prefab)) throw new InvalidOperationException("Collider data changed: " + path);
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(prefab, path);
                count += changed;
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        Debug.Log("Curved contact blending applied to " + count + " mechanism sprites. Collider data unchanged.");
    }

    static string ColliderData(GameObject root) => string.Join("\n", root.GetComponentsInChildren<Collider2D>(true).Select(EditorJsonUtility.ToJson));

    [MenuItem("Tools/Little Prince/Blend All Sandy Gate Feet")]
    public static void ApplyAllDoors()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        int doors = 0, frames = 0, changedPrefabs = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || !asset.GetComponentsInChildren<RisingStoneDoor>(true)
                .Any(d => d.GetComponentsInChildren<SpriteRenderer>(true).Any(IsDoorFoot))) continue;
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string before = ColliderData(prefab);
                bool changed = false;
                foreach (var door in prefab.GetComponentsInChildren<RisingStoneDoor>(true))
                {
                    var feet = door.GetComponentsInChildren<SpriteRenderer>(true).Where(IsDoorFoot).ToArray();
                    if (feet.Length == 0) continue;
                    var prior = feet.Select(r => r.sharedMaterial).ToArray();
                    Configure(door.transform);
                    if (!feet.Select(r => r.sharedMaterial).SequenceEqual(prior)) changed = true;
                    doors++; frames += feet.Length;
                }
                if (before != ColliderData(prefab)) throw new InvalidOperationException("Collider data changed: " + path);
                if (changed) { PrefabUtility.SaveAsPrefabAsset(prefab, path); changedPrefabs++; }
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        Debug.Log("All sandy gates covered: " + doors + " doors, " + frames + " frame sprites; updated " + changedPrefabs + " prefabs. Collider data unchanged.");
    }

    static bool IsDoorFoot(SpriteRenderer renderer)
    {
        if (renderer.sprite == null) return false;
        string name = renderer.sprite.name;
        return (name == "DoorFrame" || name == "DoorFrameBack" || name == "DoorFrameFront") &&
            AssetDatabase.GetAssetPath(renderer.sprite).StartsWith(Root + "/Art/Source/");
    }

    public static int Configure(Transform root, bool rebuildMasks = false)
    {
        int count = 0;
        foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var sprite = renderer.sprite;
            if (sprite == null) continue;
            string source = AssetDatabase.GetAssetPath(sprite);
            int fade; float limit; string key;
            switch (sprite.name)
            {
                case "FoxPlate": case "PrincePlate": fade = 15; limit = .32f; key = sprite.name; break;
                case "Lever": fade = 40; limit = .35f; key = "Lever"; break;
                case "DoorFrame": case "DoorFrameBack": case "DoorFrameFront": fade = 32; limit = .25f; key = sprite.name; break;
                case "SandMoundGround":
                    if (renderer.name != "Sand covering the paw plate") continue;
                    fade = 44; limit = .6f; key = "BuriedPlateSand"; break;
                default: continue;
            }
            if (!source.StartsWith(Root + "/Art/")) continue;
            renderer.sharedMaterial = ContactMaterial(sprite, source, key, fade, limit, rebuildMasks);
            count++;
        }
        return count;
    }

    static Material ContactMaterial(Sprite sprite, string source, string key, int fade, float limit, bool rebuild)
    {
        Directory.CreateDirectory(Masks); Directory.CreateDirectory(Materials);
        string maskPath = Masks + "/" + key + ".png";
        if (rebuild || !File.Exists(maskPath)) BuildMask(source, maskPath, fade, limit);
        var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
        string path = Materials + "/" + key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LittlePrince/DesertMechanismContact");
        if (shader == null) throw new InvalidOperationException("Missing sand contact shader.");
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.shader = shader;
        material.SetTexture("_ContactMask", mask);
        var bounds = sprite.bounds;
        material.SetVector("_SpriteRect", new Vector4(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    static void BuildMask(string source, string path, int fade, float limit)
    {
        var image = new Texture2D(2, 2);
        Texture2D mask = null;
        try
        {
            image.LoadImage(File.ReadAllBytes(source));
            int width = image.width, height = image.height;
            var pixels = image.GetPixels32();
            var values = new Color32[pixels.Length];
            int ceiling = Mathf.RoundToInt(height * limit);
            for (int x = 0; x < width; x++)
            {
                int foot = 0;
                while (foot < height && pixels[foot * width + x].a < 16) foot++;
                int end = Mathf.Min(foot + fade, ceiling);
                for (int y = 0; y < height; y++)
                {
                    float opacity = end > foot ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(foot, end, y)) : 1;
                    byte value = (byte)Mathf.RoundToInt(opacity * 255);
                    values[y * width + x] = new Color32(value, value, value, 255);
                }
            }
            mask = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            mask.SetPixels32(values); mask.Apply();
            File.WriteAllBytes(path, mask.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(image);
            if (mask != null) UnityEngine.Object.DestroyImmediate(mask);
        }
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
    }
}
