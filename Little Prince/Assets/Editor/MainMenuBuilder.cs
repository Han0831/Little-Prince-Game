using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Rebuilds Assets/Scenes/MainMenu.unity from the PlayCanvas "main-menu" layout.
// Positions / sizes are copied 1:1 from the PlayCanvas scene (1920x1080 art space).
// Running it again overwrites the scene, so manual edits to MainMenu.unity will be lost.
public static class MainMenuBuilder
{
    private const string ArtDir = "Assets/Art/UI/MainMenu/";
    private const string MusicPath = "Assets/Audio/menu_starlight.mp3";
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    // Pixel-art textures were sampled with nearest filtering in PlayCanvas
    private static readonly HashSet<string> PointFiltered = new HashSet<string>
    {
        "pixel_panel", "btn_fullscreen_off", "btn_fullscreen_on", "btn_quality_high",
        "btn_quality_low", "btn_back", "prince-fox-walk-8-frames", "rose-planet-corrected"
    };

    private static readonly Color TextBrown = new Color(0.29f, 0.22f, 0.16f);

    [MenuItem("Tools/Little Prince/Build Main Menu Scene")]
    public static void Build()
    {
        ConfigureTextures();
        BuildScene();
    }

    // ---- Import settings ----

    private static void ConfigureTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = PointFiltered.Contains(name) ? FilterMode.Point : FilterMode.Bilinear;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

#pragma warning disable 0618 // spritesheet is the simplest way to define fixed sub-rects
            if (name == "title-decorated")
            {
                // PlayCanvas element rect (0, 0.1022, 1, 0.7845) on a 2172x724 texture
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = new[]
                {
                    new SpriteMetaData { name = "title", rect = new Rect(0, 74, 2172, 568), pivot = new Vector2(0.5f, 0.5f) }
                };
            }
            else if (name == "prince-fox-walk-8-frames")
            {
                // Measured frame origins from menuWalkCycle.js (top-left origin, 420x324 windows, 1774x887 texture)
                int[,] origins =
                {
                    { 12, 85 }, { 456, 86 }, { 899, 86 }, { 1342, 85 },
                    { 12, 512 }, { 456, 514 }, { 899, 512 }, { 1342, 512 }
                };
                var frames = new SpriteMetaData[8];
                for (int i = 0; i < 8; i++)
                {
                    frames[i] = new SpriteMetaData
                    {
                        name = "walk_" + i,
                        rect = new Rect(origins[i, 0], 887 - (origins[i, 1] + 324), 420, 324),
                        alignment = (int)SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    };
                }
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = frames;
            }
#pragma warning restore 0618

            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string name)
    {
        string path = ArtDir + name + ".png";
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) Debug.LogError("MainMenuBuilder: sprite not found: " + path);
        return sprite;
    }

    private static Sprite[] LoadWalkFrames()
    {
        return AssetDatabase.LoadAllAssetsAtPath(ArtDir + "prince-fox-walk-8-frames.png")
            .OfType<Sprite>()
            .OrderBy(s => s.name)
            .ToArray();
    }

    // ---- Scene ----

    private static void BuildScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = cameraGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cameraGo.transform.position = new Vector3(0, 0, -10);
        cameraGo.AddComponent<AudioListener>(); // without a listener the menu music is silent

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var canvasGo = new GameObject("MainMenuCanvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        // Expand keeps the whole 1920x1080 art visible; the blurred background fills the rest
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasGo.AddComponent<GraphicRaycaster>();
        var root = (RectTransform)canvasGo.transform;

        Stretch("Background", root, LoadSprite("menu_bg_blur"), Color.white);

        // ---- Art (fixed 1920x1080) ----
        RectTransform art = Rect("Art", root, Vector2.zero, new Vector2(1920, 1080));
        // Mirrored copies around the sky line up edge to edge, so screens wider or taller than 16:9
        // keep a continuous sky instead of showing the blurred background at the sides
        Sprite skySprite = LoadSprite("sky");
        var skySize = new Vector2(1920, 1080.15f);
        Img(Rect("Sky", art, Vector2.zero, skySize), skySprite);
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0 && y == 0) continue;
                RectTransform tile = Img(Rect("Sky_" + x + "_" + y, art, new Vector2(x * skySize.x, y * skySize.y), skySize), skySprite);
                tile.localScale = new Vector3(x == 0 ? 1 : -1, y == 0 ? 1 : -1, 1);
            }
        }

        RectTransform clouds = Stretch("Clouds", art, null, Color.white);
        var cloudRects = new[]
        {
            Img(Rect("Cloud_0", clouds, new Vector2(256.25f, -14.815f), new Vector2(192.12f, 105.63f)), LoadSprite("cloud_0")),
            Img(Rect("Cloud_1", clouds, new Vector2(-566.77f, -215.33f), new Vector2(278.02f, 264.09f)), LoadSprite("cloud_1")),
            Img(Rect("Cloud_2", clouds, new Vector2(590.86f, -311.1f), new Vector2(243.77f, 359.27f)), LoadSprite("cloud_2")),
            Img(Rect("Cloud_3", clouds, new Vector2(-807.93f, -463.75f), new Vector2(133.49f, 153.81f)), LoadSprite("cloud_3")),
        };

        RectTransform planet = Img(Rect("Planet", art, new Vector2(-6.107f, -575.48f), new Vector2(1190, 1190)), LoadSprite("rose-planet-corrected"));
        RectTransform shade = Img(Rect("PlanetShade", art, new Vector2(15.09f, -575.48f), new Vector2(1213.06f, 1213.06f)), LoadSprite("planet_shade"));
        shade.gameObject.SetActive(false);
        RectTransform fox = Img(Rect("Fox", art, new Vector2(-186.02f, -112.6f), new Vector2(266.41f, 157.29f)), LoadSprite("fox"));
        fox.gameObject.SetActive(false);
        RectTransform prince = Img(Rect("Prince", art, new Vector2(-52.53f, 0.29f), new Vector2(267.57f, 323.87f)), LoadSprite("prince"));
        prince.gameObject.SetActive(false);

        Sprite[] walkFrames = LoadWalkFrames();
        RectTransform walk = Rect("PrinceFoxWalk", art, new Vector2(-43.358f, -154.869f), new Vector2(386.4f, 298.08f), new Vector2(0.5f, 0f));
        Img(walk, walkFrames.FirstOrDefault());
        var walkCycle = walk.gameObject.AddComponent<MenuWalkCycle>();
        SetRefs(walkCycle, ("frames", walkFrames));

        RectTransform title = Img(Rect("Title", art, new Vector2(9.0f, 341.86f), new Vector2(1025.59f, 267.57f)), LoadSprite("title-decorated"));
        Button start = MakeButton("StartButton", art, new Vector2(-0.58f, -301.52f), new Vector2(428.34f, 155.55f), LoadSprite("start-decorated"));
        Button settings = MakeButton("SettingsButton", art, new Vector2(837.82f, 386.84f), new Vector2(182.83f, 198.5f), LoadSprite("btn_settings"));

        var anim = art.gameObject.AddComponent<MenuAnimation>();
        SetRefs(anim,
            ("planet", planet), ("prince", prince), ("fox", fox), ("title", title),
            ("startButton", start.transform), ("settingsButton", settings.transform),
            ("clouds", cloudRects));

        // ---- Settings panel ----
        RectTransform panel = Stretch("SettingsPanel", root, null, Color.white);
        Image dim = Stretch("Dim", panel, null, new Color(0.05f, 0.08f, 0.1f, 0.45f)).GetComponent<Image>();
        dim.raycastTarget = true; // swallow clicks behind the card
        RectTransform card = Img(Rect("Card", panel, Vector2.zero, new Vector2(680, 528)), LoadSprite("pixel_panel"));

        Button fullscreen = MakeButton("FullscreenButton", card, new Vector2(0, 98), new Vector2(480, 78), LoadSprite("btn_fullscreen_off"));
        Button quality = MakeButton("QualityButton", card, new Vector2(0, 8), new Vector2(480, 78), LoadSprite("btn_quality_high"));
        Button back = MakeButton("SettingsBackButton", card, new Vector2(0, -185), new Vector2(320, 78), LoadSprite("btn_back"));

        MakeText("VolumeLabel", card, new Vector2(-166, -61), new Vector2(150, 34), "VOLUME");
        TMP_Text volumeText = MakeText("VolumePercentage", card, new Vector2(183, -61), new Vector2(120, 34), "100%");
        Slider slider = MakeVolumeSlider(card, out GameObject volumeFill);

        // Vertical keyboard / gamepad navigation inside the card; left/right on the slider changes volume
        SetNav(fullscreen, null, quality);
        SetNav(quality, fullscreen, slider);
        SetNav(slider, quality, back);
        SetNav(back, slider, null);

        panel.gameObject.SetActive(false);

        // ---- Fade + music ----
        Image fade = Stretch("Fade", root, null, new Color(0, 0, 0, 0)).GetComponent<Image>();

        var musicGo = new GameObject("MenuMusic");
        musicGo.transform.SetParent(root, false);
        var music = musicGo.AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        music.volume = 0.6f;
        music.loop = true;
        music.playOnAwake = true;

        var menu = canvasGo.AddComponent<MainMenu>();
        SetRefs(menu,
            ("menuAnimation", anim), ("fade", fade), ("settingsPanel", panel.gameObject), ("music", music),
            ("startButton", start), ("settingsButton", settings), ("fullscreenButton", fullscreen),
            ("qualityButton", quality), ("settingsBackButton", back),
            ("fullscreenOffSprite", LoadSprite("btn_fullscreen_off")), ("fullscreenOnSprite", LoadSprite("btn_fullscreen_on")),
            ("qualityHighSprite", LoadSprite("btn_quality_high")), ("qualityLowSprite", LoadSprite("btn_quality_low")),
            ("volumeSlider", slider), ("volumeText", volumeText), ("volumeFill", volumeFill));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildFirst(ScenePath);
        Debug.Log("MainMenuBuilder: built " + ScenePath);
    }

    // ---- Helpers ----

    private static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    private static RectTransform Stretch(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (sprite != null || color != Color.white)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
        }
        return rt;
    }

    private static RectTransform Img(RectTransform rt, Sprite sprite, Color? color = null)
    {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color ?? Color.white;
        img.raycastTarget = false;
        return rt;
    }

    private static Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
    {
        RectTransform rt = Img(Rect(name, parent, pos, size), sprite);
        Image img = rt.GetComponent<Image>();
        img.raycastTarget = true;

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        rt.gameObject.AddComponent<MenuButtonHover>();
        return button;
    }

    private static TMP_Text MakeText(string name, Transform parent, Vector2 pos, Vector2 size, string text)
    {
        RectTransform rt = Rect(name, parent, pos, size);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 25;
        tmp.color = TextBrown;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Slider MakeVolumeSlider(Transform card, out GameObject fill)
    {
        RectTransform track = Img(Rect("VolumeSlider", card, new Vector2(0, -105), new Vector2(480, 38)), null, new Color(0.33f, 0.24f, 0.16f));
        track.GetComponent<Image>().raycastTarget = true;
        Img(Rect("VolumeTrackInset", track, Vector2.zero, new Vector2(468, 26)), null, new Color(0.76f, 0.63f, 0.38f));

        RectTransform fillArea = Rect("Fill Area", track, Vector2.zero, new Vector2(438, 16));
        RectTransform fillRect = Stretch("VolumeFill", fillArea, null, new Color(0.91f, 0.52f, 0.19f));

        // Handle is 36 wide (PlayCanvas handleSize 0.075 * 480); inset the slide area so it stays inside the track
        RectTransform slideArea = Stretch("Handle Slide Area", track, null, Color.white);
        slideArea.offsetMin = new Vector2(18, 0);
        slideArea.offsetMax = new Vector2(-18, 0);
        RectTransform handle = Img(Rect("VolumeHandle", slideArea, Vector2.zero, new Vector2(36, 48)), null, new Color(0.38f, 0.27f, 0.16f));
        handle.GetComponent<Image>().raycastTarget = true;
        Img(Rect("VolumeHandleGold", handle, Vector2.zero, new Vector2(26, 38)), null, new Color(1f, 0.79f, 0.37f));
        Img(Rect("VolumeHandleHighlight", handle, new Vector2(-4, 0), new Vector2(6, 22)), null, new Color(1f, 0.94f, 0.68f));

        var slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        ColorBlock colors = slider.colors;
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        slider.colors = colors;

        fill = fillRect.gameObject;
        return slider;
    }

    private static void SetNav(Selectable s, Selectable up, Selectable down)
    {
        var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
        s.navigation = nav;
    }

    private static void SetRefs(Object target, params (string field, object value)[] refs)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in refs)
        {
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError("MainMenuBuilder: field not found: " + target.GetType().Name + "." + field);
                continue;
            }
            if (value is System.Array array)
            {
                prop.arraySize = array.Length;
                for (int i = 0; i < array.Length; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = (Object)array.GetValue(i);
            }
            else
            {
                prop.objectReferenceValue = (Object)value;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddSceneToBuildFirst(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
