using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LittlePrince.Level01;
using LittlePrince.Level02;
using LittlePrince.UI;

// Adds height to the desert journey so each puzzle also asks for the travellers' own moves:
// the Prince's glide (hold jump) and the Fox's double jump. Safe to run again: it rebuilds its own pieces.
//   2 · The block sinks straight down at the pit's edge; the far bank is a high ledge.
//   3 · The buried paw plate sits on the ground; the far-side lever stays on its stepped ledge.
//   4 · The cloth bridge stops at a pillar; a high far bank needs a long jump or a glide.
//   5 · Fox's sundial stands on a floating ledge only a double jump reaches.
public static class Level02TerrainPass
{
    const string Root = "Assets/Levels/Level02";
    const string Prefix = "Terrain · ";
    static Sprite stone;

    [MenuItem("Tools/Little Prince/Level02/Apply Terrain Pass")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        stone = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Journey/Stone.png");
        if (stone == null) throw new InvalidOperationException("Missing Stone art.");
        BlendSandPiles();
        Edit("Journey_01_Dune", DuneSection);
        Edit("Journey_02_Stone", StoneSection);
        Edit("Journey_03_BuriedGate", GateSection);
        Edit("Journey_04_Wind", WindSection);
        Edit("Journey_05_Sundials", SundialSection);
        var ui = AssetDatabase.LoadAssetAtPath<LevelUIConfig>(Root + "/Data/Level02JourneyUI.asset");
        if (ui != null && ui.sectionHints != null && ui.sectionHints.Length >= 5)
        {
            ui.sectionHints[1] = "Push the stone into the pit together. Climb onto it. Prince: hold jump to glide. Fox: double-jump to the far bank.";
            ui.sectionHints[2] = "Prince: press E to dig the sand. Fox: hold the paw plate. Prince: cross the gate and pull the lever on the ledge.";
            ui.sectionHints[3] = "Hold E or J at the windmill. Cross the bridge, then jump from the pillar. Prince: hold jump to glide.";
            ui.sectionHints[4] = "Fox: double-jump onto the ledge and hold J. Prince: hold E at the lower sundial.";
            EditorUtility.SetDirty(ui);
        }
        AssetDatabase.SaveAssets();
        Level02CliffEdges.Apply();
        Debug.Log("Level02 terrain pass applied.");
    }

    const string SandSource = Root + "/Art/Journey/SandMound.png";
    const string SandBlended = Root + "/Art/Journey/SandMoundGround.png";

    // The generated sand piles are a saturated orange; the ground's sand is paler. Repaint the pile in the
    // ground's sand palette (matching brightness ranks) and let its foot fade into the ground's sand,
    // then point every sand pile in the journey at the repainted art.
    [MenuItem("Tools/Little Prince/Level02/Blend Sand Piles")]
    public static void BlendSandPiles()
    {
        var ground = new Texture2D(2, 2); ground.LoadImage(System.IO.File.ReadAllBytes(Root + "/Art/Source/GroundUnified.png"));
        var pile = new Texture2D(2, 2); pile.LoadImage(System.IO.File.ReadAllBytes(SandSource));
        float Luma(Color c) => .299f * c.r + .587f * c.g + .114f * c.b;
        // The ground shader maps world y to v = .765 + y / 8.667; rows 505–545 are the sand layer just below its surface.
        var palette = new System.Collections.Generic.List<Color>();
        for (int y = 505; y <= 545; y++) for (int x = 0; x < ground.width; x += 2) { var c = ground.GetPixel(x, y); if (c.a > .5f) palette.Add(c); }
        palette.Sort((a, b) => Luma(a).CompareTo(Luma(b)));
        var surface = palette[palette.Count / 2];
        var source = pile.GetPixels(); int w = pile.width, h = pile.height;
        var ranks = source.Where(c => c.a > .5f).Select(Luma).OrderBy(v => v).ToArray();
        var output = new Color[source.Length];
        const int Fade = 22;
        for (int x = 0; x < w; x++)
        {
            int foot = 0; while (foot < h && source[foot * w + x].a < .5f) foot++;
            for (int y = 0; y < h; y++)
            {
                var c = source[y * w + x];
                if (c.a <= 0) { output[y * w + x] = c; continue; }
                int rank = Array.BinarySearch(ranks, Luma(c)); if (rank < 0) rank = ~rank;
                var mapped = palette[Mathf.Clamp((int)((long)rank * palette.Count / ranks.Length), 0, palette.Count - 1)];
                float t = Mathf.Clamp01((y - foot) / (float)Fade);
                mapped = Color.Lerp(surface, mapped, t);
                mapped.a = c.a * Mathf.SmoothStep(0, 1, t);
                output[y * w + x] = mapped;
            }
        }
        var result = new Texture2D(w, h, TextureFormat.RGBA32, false); result.SetPixels(output); result.Apply();
        System.IO.File.WriteAllBytes(SandBlended, result.EncodeToPNG());
        AssetDatabase.ImportAsset(SandBlended);
        var importer = (TextureImporter)AssetImporter.GetAtPath(SandBlended);
        var original = (TextureImporter)AssetImporter.GetAtPath(SandSource);
        var settings = new TextureImporterSettings(); original.ReadTextureSettings(settings); importer.SetTextureSettings(settings);
        importer.textureCompression = original.textureCompression; importer.SaveAndReimport();
        var blended = AssetDatabase.LoadAssetAtPath<Sprite>(SandBlended);
        foreach (var name in new[] { "Journey_01_Dune", "Journey_02_Stone", "Journey_03_BuriedGate", "Journey_04_Wind", "Journey_05_Sundials" })
        {
            string path = Root + "/Segments/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.sprite != null && r.sprite.name == "SandMound") { r.sprite = blended; changed = true; }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    static void DuneSection(Transform room)
    {
        // Sink the pile's faded foot into the ground's sand surface.
        Child(room, "Dune sand").localPosition = new Vector3(29.5f, -.12f, 0);
        Level02SandContact.Configure(room);
    }

    static void Edit(string name, Action<Transform> change)
    {
        string path = Root + "/Segments/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var old in root.transform.Cast<Transform>().Where(t => t.name.StartsWith(Prefix)).ToArray())
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            change(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // A solid sandstone block, drawn with the same stone art as the dune.
    static GameObject Block(Transform room, string name, float left, float right, float bottom, float top)
    {
        float width = right - left, height = top - bottom;
        var obj = new GameObject(Prefix + name); obj.transform.SetParent(room, false);
        obj.transform.localPosition = new Vector3((left + right) * .5f, bottom, 0); obj.layer = 6;
        var box = obj.AddComponent<BoxCollider2D>(); box.size = new Vector2(width, height); box.offset = Vector2.up * height * .5f;
        var art = new GameObject("Stone"); art.transform.SetParent(obj.transform, false);
        art.transform.localScale = new Vector3(width / stone.bounds.size.x, 1.05f * height / stone.bounds.size.y, 1);
        var r = art.AddComponent<SpriteRenderer>(); r.sprite = stone; r.sortingOrder = 4;
        ConfigureBlockArtwork(obj.transform);
        return obj;
    }

    // Use the generated gate-step variants at uniform scale, aligned to the authored collider.
    public static bool ConfigureBlockArtwork(Transform block)
    {
        string file;
        switch (block.name)
        {
            case Prefix + "low sand step": file = "StoneStep_Low"; break;
            case Prefix + "paw plate rock": file = "StoneStep_High"; break;
            case Prefix + "lever step": file = "StoneStep_Lever"; break;
            case Prefix + "lever ledge": file = "StoneStep_Ledge"; break;
            default: return false;
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/StoneSteps/" + file + ".png");
        if (sprite == null) throw new InvalidOperationException("Missing generated platform artwork: " + file);
        var box = block.GetComponent<BoxCollider2D>();
        var art = block.Find("Stone");
        var renderer = art.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        float scale = box.size.y / sprite.bounds.size.y;
        art.localScale = new Vector3(scale, scale, 1);
        art.localPosition = new Vector3(box.offset.x, box.offset.y - box.size.y * .5f, 0);
        return true;
    }

    // The buried plate sits on the ground; only the far-side lever needs a raised stone formation.
    public static SpriteRenderer[] ConfigureGateStepArtwork(Transform room)
    {
        return new[]
        {
            StepSurface(room, "exit stone surface", "lever step", "lever ledge", "StoneSteps_Exit")
        };
    }

    static SpriteRenderer StepSurface(Transform room, string name, string lowName, string highName, string file)
    {
        var low = Child(room, Prefix + lowName).GetComponent<BoxCollider2D>();
        var high = Child(room, Prefix + highName).GetComponent<BoxCollider2D>();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/StoneSteps/" + file + ".png");
        if (sprite == null) throw new InvalidOperationException("Missing continuous stone artwork: " + file);
        var art = room.Find(Prefix + name);
        if (art == null)
        {
            art = new GameObject(Prefix + name, typeof(SpriteRenderer)).transform;
            art.SetParent(room, false);
        }
        float left = low.transform.localPosition.x + low.offset.x - low.size.x * .5f;
        float right = high.transform.localPosition.x + high.offset.x + high.size.x * .5f;
        float top = high.transform.localPosition.y + high.offset.y + high.size.y * .5f;
        float scale = (right - left) / sprite.bounds.size.x;
        art.localPosition = new Vector3(left, top, 0);
        art.localScale = new Vector3(scale, scale, 1);
        var renderer = art.GetComponent<SpriteRenderer>();
        var lowArt = low.transform.Find("Stone").GetComponent<SpriteRenderer>();
        var highArt = high.transform.Find("Stone").GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = lowArt.sortingLayerID;
        renderer.sortingOrder = lowArt.sortingOrder;
        lowArt.enabled = false;
        highArt.enabled = false;
        return renderer;
    }

    // A thin sandstone ledge that can be jumped through from below.
    static GameObject Shelf(Transform room, string name, float left, float right, float top)
    {
        float width = right - left;
        var obj = new GameObject(Prefix + name); obj.transform.SetParent(room, false);
        obj.transform.localPosition = new Vector3((left + right) * .5f, top - .3f, 0); obj.layer = 6;
        var box = obj.AddComponent<BoxCollider2D>(); box.size = new Vector2(width, .3f); box.offset = Vector2.up * .15f;
        Level02JourneyBuilder.OneWay(box);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Source/FloatingPlatform.png");
        var art = new GameObject("FloatingPlatform"); art.transform.SetParent(obj.transform, false);
        float scale = width / sprite.bounds.size.x; art.transform.localScale = new Vector3(scale, scale, 1);
        art.transform.localPosition = Vector3.up * (.3f + .18f * scale);
        var r = art.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingOrder = 4;
        return obj;
    }

    static Transform Child(Transform room, string name) =>
        room.Cast<Transform>().FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException("Missing " + name + " in " + room.name);

    static void StoneSection(Transform room)
    {
        Level02StonePitBuilder.Configure(room);
    }

    static void GateSection(Transform room)
    {
        Child(room, "Fox paw plate").localPosition = new Vector3(27, 0, 0);
        Child(room, "Sand covering the paw plate").localPosition = new Vector3(27, -.14f, 0);
        Block(room, "lever step", 43, 45.5f, 0, 1.2f);
        Block(room, "lever ledge", 45.5f, 51, 0, 2.4f);
        Child(room, "Prince lever").localPosition = new Vector3(48, 2.4f, 0);
        ConfigureGateStepArtwork(room);
        Level02SandContact.Configure(room);
    }

    static void WindSection(Transform room)
    {
        // The cloth now spans only the near half of the pit, up to a pillar.
        var bridge = Child(room, "Cloth bridge");
        bridge.localPosition = new Vector3(29.5f, -.2f, 0);
        bridge.GetComponent<BoxCollider2D>().size = new Vector2(7, .2f);
        var cloth = Child(bridge, "ClothBridge");
        float uniform = cloth.localScale.y;
        cloth.localScale = new Vector3(uniform * 7f / 16f, uniform, 1);
        Block(room, "storm pillar", 33, 36, -4, 1.6f);
    }

    static void SundialSection(Transform room)
    {
        var puzzle = room.GetComponent<DesertSundial>();
        // A floating ledge: Fox jumps up through it, the Prince walks underneath to the exit.
        Shelf(room, "fox dial ledge", 28.5f, 33.5f, 3.6f);
        puzzle.foxDial.transform.localPosition = new Vector3(puzzle.foxX, 3.6f, 0);
        Child(room, "Sundial alignment progress").localPosition = new Vector3(28, 6.2f, 0);
    }
}
