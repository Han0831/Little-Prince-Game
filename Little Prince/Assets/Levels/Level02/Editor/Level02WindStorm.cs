using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;
using LittlePrince.Level02;

// Windmill section polish: key prompts at the mill, rock under the bridge piers,
// and a pixel sandstorm that hides the bridge until the windmill blows it away.
public static class Level02WindStorm
{
    const string Root = "Assets/Levels/Level02";
    const string Segment = Root + "/Segments/Journey_04_Wind.prefab";
    const string ArtDir = Root + "/Art/Journey/";
    const int PixelsPerUnit = 10;
    static readonly Color Light = new Color32(247, 219, 168, 255), Mid = new Color32(231, 188, 124, 255), Dark = new Color32(207, 152, 90, 255);
    static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    [MenuItem("Tools/Little Prince/Level02/Add Wind Sandstorm")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        var cloudA = Texture("Sandstorm_A", 170, 80, 3.1f, false);
        var cloudB = Texture("Sandstorm_B", 170, 80, 11.7f, false);
        var streaks = Texture("Sandstorm_Streaks", 170, 80, 27.3f, true);
        var ground = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Data/DesertUnifiedGround.mat");
        if (ground == null) throw new InvalidOperationException("Missing desert ground material.");
        var root = PrefabUtility.LoadPrefabContents(Segment);
        try
        {
            var wind = root.GetComponent<DesertWindBridge>();
            foreach (var name in new[] { "Bridge pier rock L", "Bridge pier rock R", "Sandstorm" }) Remove(root.transform, name);
            foreach (var old in wind.mill.GetComponents<DesertWindPrompt>()) UnityEngine.Object.DestroyImmediate(old);

            // Rock columns under each pier, sampled from the same world-space sandstone as the cliffs.
            Pier(root.transform, ground, "Bridge pier rock L", 25.5f, 28.9f);
            Pier(root.transform, ground, "Bridge pier rock R", 39.1f, 42.5f);

            var stormObj = new GameObject("Sandstorm");
            stormObj.transform.SetParent(root.transform, false);
            stormObj.transform.localPosition = new Vector3(34, .4f, 0);
            var storm = stormObj.AddComponent<DesertSandstorm>();
            storm.layers = new[]
            {
                Layer(stormObj.transform, cloudA, new Vector3(0, .3f, 0), 1.15f, 30, .95f),
                Layer(stormObj.transform, cloudB, new Vector3(-.6f, -.4f, 0), 1f, 31, .9f),
                Layer(stormObj.transform, streaks, new Vector3(.5f, .2f, 0), 1.05f, 32, .9f),
            };
            storm.bridgeArt = wind.bridge.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var art in storm.bridgeArt) { var c = art.color; c.a = 0; art.color = c; }
            wind.storm = storm;

            var prince = wind.mill.gameObject.AddComponent<DesertWindPrompt>();
            prince.wind = wind; prince.role = CharacterRole.Prince; prince.side = -1.4f;
            var fox = wind.mill.gameObject.AddComponent<DesertWindPrompt>();
            fox.wind = wind; fox.role = CharacterRole.Fox; fox.side = 1.4f;
            Level02WindFoundation.Configure(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, Segment);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
    }

    static void Pier(Transform parent, Material ground, string name, float left, float right)
    {
        const float top = -2.75f, bottom = -40f;
        var obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        obj.name = name;
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<MeshCollider>());
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3((left + right) * .5f, (top + bottom) * .5f, 0);
        obj.transform.localScale = new Vector3(right - left, top - bottom, 1);
        var r = obj.GetComponent<MeshRenderer>();
        r.sharedMaterial = ground; r.sortingOrder = 1;
    }

    static SpriteRenderer Layer(Transform parent, Sprite sprite, Vector3 position, float scale, int order, float alpha)
    {
        var obj = new GameObject(sprite.name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = new Vector3(scale, scale, 1);
        var r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite; r.sortingOrder = order; r.color = new Color(1, 1, 1, alpha);
        return r;
    }

    // Billowing dust (or wind streaks) with a few flat sand tones and ordered-dither edges.
    static Sprite Texture(string name, int w, int h, float seed, bool streaks)
    {
        string path = ArtDir + name + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)w, ny = y / (float)h;
                float dx = Mathf.Abs(2 * nx - 1), dy = Mathf.Abs(2 * ny - 1);
                float mask = Mathf.Clamp01(1 - (Mathf.Pow(dx, 3) + Mathf.Pow(dy, 2.2f)));
                float n, density;
                if (streaks)
                {
                    n = Fbm(x / 60f + seed, y / 2.5f + seed);
                    density = (n - .62f) * 3f * mask;
                }
                else
                {
                    float warp = Fbm(x / 30f + seed * 2, y / 30f) * 3;
                    n = Fbm(x / 24f + seed + warp, y / 16f + seed);
                    // Fade to nothing at the texture border so no straight edge shows.
                    density = Mathf.Min(n * .9f + mask * 1.05f - .62f, mask * .9f - .04f);
                }
                float threshold = (Bayer[(y & 3) * 4 + (x & 3)] + .5f) / 16f;
                float a = density > .3f ? 1 : density > .12f ? .82f : density > 0 && density / .12f > threshold ? .55f : 0;
                var c = n > .6f ? Light : n > .42f ? Mid : Dark;
                if (streaks) c = Light;
                c.a = a;
                tex.SetPixel(x, y, c);
            }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PixelsPerUnit; imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Fbm(float x, float y)
    {
        float sum = 0, amp = .5f, norm = 0;
        for (int i = 0; i < 4; i++) { sum += Mathf.PerlinNoise(x, y) * amp; norm += amp; amp *= .5f; x *= 2.03f; y *= 2.03f; }
        return sum / norm;
    }
}
