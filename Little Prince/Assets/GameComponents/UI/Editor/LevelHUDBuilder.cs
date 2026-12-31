using System.IO;
using LittlePrince.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Generates the shared in-level HUD: pixel font asset, nine-slice pixel sprites and the LevelHUD prefab.
// Every level instantiates the same prefab and supplies its own LevelUIConfig.
public static class LevelHUDBuilder
{
    const string Root = "Assets/GameComponents/UI";
    public const string PrefabPath = Root + "/LevelHUD.prefab";
    const string PauseArt = Root + "/Sprites/PauseMenu/";
    const float MenuPixel = 2;   // HUD canvas units per pause menu art pixel
    static readonly Vector2 GearSize = new Vector2(104, 113);   // btn_settings.png's proportions
    const string FontPath = Root + "/Fonts/PixelifySans.ttf";
    const string FontAssetPath = Root + "/Fonts/PixelifySans SDF.asset";
    const float PixelScale = 3f; // one sprite pixel = three reference-resolution units
    // Pixelify Sans is drawn on a 1/20 em grid, so 20 is the size where one font pixel is one reference pixel.
    const float TextSize = 20;

    static readonly Color Ink = Hex("3a2a22"), Cream = Hex("f7eccb"), CreamShade = Hex("dcc9a0");
    static readonly Color Bark = Hex("4a3528"), BarkLight = Hex("6b5040"), BarkShade = Hex("33241b");
    static readonly Color Gold = Hex("f2c14e"), Muted = Hex("8a6a4a");
    static TMP_FontAsset font;
    static Sprite panel, key, outline, tail, pipFull, pipEmpty, arrowTip;
    static Material shadowText;

    [MenuItem("Tools/Little Prince/UI/Rebuild Level HUD Prefab")]
    public static GameObject Build()
    {
        Directory.CreateDirectory(Root + "/Sprites");
        font = FontAsset();
        // Pixelify's strokes are one font-pixel wide; a touch of dilation keeps them solid without closing counters at HUD sizes.
        font.material.SetFloat(ShaderUtilities.ID_FaceDilate, .05f); EditorUtility.SetDirty(font.material);
        panel = PixelSprite("panel", 12, 4, (x, y) => Frame(x, y, 12, Ink, y >= 9 ? CreamShade : Cream));
        key = PixelSprite("key", 12, 4, (x, y) => Frame(x, y, 12, Hex("2a1d16"), y == 1 ? BarkLight : y == 10 ? BarkShade : Bark));
        outline = PixelSprite("outline", 12, 4, (x, y) => Frame(x, y, 12, Ink, y >= 9 ? new Color(.82f, .82f, .82f) : Color.white));
        tail = Tail();
        // Diamonds for checkpoint progress: gold when saved, an outline (tinted per background) when ahead.
        pipFull = PixelSprite("pip_full", 7, 0, (x, y) => Diamond(x, y, Ink, Gold));
        pipEmpty = PixelSprite("pip_empty", 7, 0, (x, y) => Diamond(x, y, Color.white, Color.clear));
        arrowTip = PixelSprite("arrow", 4, 0, (x, y) =>
        {
            int distance = Mathf.Abs(y - 3);
            if (distance > 3 - x) return Color.clear;
            return distance == 3 - x || x == 0 ? Ink : Color.white;
        }, 7);
        shadowText = ShadowMaterial();

        var canvas = new GameObject("Level HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 10;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var hud = canvas.AddComponent<LevelHUD>();

        var gameplay = Rect("Gameplay", canvas.transform); Stretch(gameplay);
        hud.gameplayGroup = gameplay.gameObject.AddComponent<CanvasGroup>();
        hud.promptLayer = Rect("Prompts", gameplay); Stretch(hud.promptLayer);
        hud.promptTemplate = Prompt(hud.promptLayer);
        hud.princeArrow = Arrow("Prince off-screen arrow", hud.promptLayer);
        hud.foxArrow = Arrow("Fox off-screen arrow", hud.promptLayer);
        Title(hud, gameplay);

        // Section hint: cream scroll at the top, wraps to two lines.
        var hint = Rect("Section hint", gameplay); Anchor(hint, new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(860, 0));
        Sliced(hint, panel, Color.white);
        var hintLayout = hint.gameObject.AddComponent<VerticalLayoutGroup>(); hintLayout.padding = new RectOffset(24, 24, 14, 20); hintLayout.childControlHeight = hintLayout.childControlWidth = true;
        hint.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hud.hintLabel = Text("Hint text", hint, TextSize, Ink, TextAlignmentOptions.Center);

        hud.checkpointLabel = Pill("Checkpoint", gameplay, new Vector2(.5f, 0), new Vector2(0, 16), TextSize, .85f, out hud.checkpointGroup);
        var pill = hud.checkpointLabel.transform.parent;
        var pillRow = pill.GetComponent<HorizontalLayoutGroup>(); pillRow.spacing = 16; pillRow.childAlignment = TextAnchor.MiddleCenter;
        hud.progress = Pips("Checkpoint progress", pill, CreamShade); hud.progress.transform.SetAsFirstSibling();
        var gear = GearButton(gameplay);

        // Outside the gameplay group so the ending line and credits stay visible when gameplay UI hides.
        hud.toastLabel = Pill("Toast", canvas.transform, new Vector2(.5f, 1), new Vector2(0, -124), TextSize, 1, out hud.toastGroup);
        hud.credits = Text("Music credits", Rect("Credits", canvas.transform), TextSize, Cream, TextAlignmentOptions.Center);
        Anchor((RectTransform)hud.credits.transform.parent, new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(1170, 100));
        Stretch((RectTransform)hud.credits.transform);

        // Pause menu dims the world; the controls card is drawn above it so the pause menu can open it too.
        hud.pause = Pause(canvas.transform);
        hud.controlsCard = Card(canvas.transform);
        hud.pause.controlsCard = hud.controlsCard;
        hud.pause.gear = gear; hud.pause.gearHover = gear.GetComponent<MenuButtonHover>();

        // Full-screen overlays start transparent so they never cover the level in the Scene view.
        var fade = Rect("Story fade", canvas.transform); Stretch(fade);
        var black = fade.gameObject.AddComponent<Image>(); black.color = Color.black; black.raycastTarget = false;
        hud.fade = fade.gameObject.AddComponent<CanvasGroup>(); hud.fade.blocksRaycasts = false; hud.fade.alpha = 0;

        var prefab = PrefabUtility.SaveAsPrefabAsset(canvas, PrefabPath);
        Object.DestroyImmediate(canvas);
        Debug.Log("Level HUD prefab built at " + PrefabPath);
        return prefab;
    }

    public static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? Build();

    static TMP_FontAsset FontAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null) return existing;
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        var asset = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
        asset.name = "PixelifySans SDF";
        asset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·—…", out var missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log("PixelifySans lacks: " + missing + " (falls back to LiberationSans)");
        asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        AssetDatabase.CreateAsset(asset, FontAssetPath);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        foreach (var atlas in asset.atlasTextures) { atlas.name = asset.name + " Atlas"; AssetDatabase.AddObjectToAsset(atlas, asset); }
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static HUDPrompt Prompt(Transform parent)
    {
        var root = Rect("Prompt template", parent); root.sizeDelta = Vector2.zero;
        var prompt = root.gameObject.AddComponent<HUDPrompt>();
        prompt.group = root.gameObject.AddComponent<CanvasGroup>(); prompt.group.blocksRaycasts = false;
        var bubble = Rect("Bubble", root); bubble.pivot = new Vector2(.5f, 0); bubble.anchoredPosition = Vector2.zero;
        prompt.frame = Sliced(bubble, outline, Color.white);
        var row = bubble.gameObject.AddComponent<HorizontalLayoutGroup>(); row.padding = new RectOffset(9, 14, 8, 11); row.spacing = 10;
        row.childAlignment = TextAnchor.MiddleCenter; row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fit = bubble.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var keyBox = Rect("Key", bubble); Sliced(keyBox, key, Color.white);
        var keyLayout = keyBox.gameObject.AddComponent<HorizontalLayoutGroup>(); keyLayout.padding = new RectOffset(10, 10, 4, 7); keyLayout.childControlWidth = keyLayout.childControlHeight = true;
        var keyMin = keyBox.gameObject.AddComponent<LayoutElement>(); keyMin.minWidth = 34; keyMin.minHeight = 32;
        prompt.keyLabel = Text("Key text", keyBox, TextSize, Cream, TextAlignmentOptions.Center);
        prompt.verbLabel = Text("Verb", bubble, TextSize, Ink, TextAlignmentOptions.Left); prompt.verbLabel.textWrappingMode = TextWrappingModes.NoWrap;
        var pointer = Rect("Tail", bubble); pointer.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        pointer.anchorMin = pointer.anchorMax = new Vector2(.5f, 0); pointer.pivot = new Vector2(.5f, 1);
        pointer.anchoredPosition = new Vector2(0, PixelScale); pointer.sizeDelta = new Vector2(7, 4) * PixelScale;
        prompt.tail = pointer.gameObject.AddComponent<Image>(); prompt.tail.sprite = tail; prompt.tail.raycastTarget = false;
        return prompt;
    }

    // The pause menu uses the main menu's art (ArtDesign/pause_menu_art.py makes the sprites). Everything is placed in art pixels,
    // measured from the top centre of its panel, and drawn at one MenuPixel scale so nothing is stretched.
    static PauseMenu Pause(Transform parent)
    {
        ImportPauseArt();
        var root = Rect("Pause menu", parent); Stretch(root);
        var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(.05f, .08f, .1f, .45f);
        var menu = root.gameObject.AddComponent<PauseMenu>();
        menu.group = root.gameObject.AddComponent<CanvasGroup>(); menu.group.alpha = 0;

        var main = MenuPage("Settings page", root, "panel_settings");
        menu.mainPage = main.gameObject;
        menu.close = ArtButton("Close", main, "btn_close", 90, 7);
        menu.close.navigation = new Navigation { mode = Navigation.Mode.None }; // Esc / Start already closes the menu
        menu.resume = ArtButton("Resume", main, "btn_resume", 0, 40);
        menu.mainMenu = ArtButton("Main menu", main, "btn_main_menu", 0, 68);
        menu.quit = ArtButton("Quit game", main, "btn_quit_game", 0, 96);
        menu.audioSettings = ArtButton("Audio settings", main, "btn_audio_settings", 0, 124);

        var resume = MenuPage("Resume page", root, "panel_resume");
        menu.resumePage = resume.gameObject;
        menu.continueGame = ArtButton("Continue", resume, "btn_continue", 0, 40);
        menu.checkpoint = ArtButton("Checkpoint", resume, "btn_checkpoint", 0, 68);
        menu.resumeBack = ArtButton("Back", resume, "btn_back", 0, 124);

        var audio = MenuPage("Audio page", root, "panel_audio");
        menu.audioPage = audio.gameObject;
        ArtImage("BGM label", audio, "label_bgm_volume", 0, 40);
        menu.bgmMinus = ArtButton("BGM minus", audio, "btn_minus", -86, 52);
        menu.bgm = MenuSlider("BGM slider", audio, 57);
        menu.bgmPlus = ArtButton("BGM plus", audio, "btn_plus", 86, 52);
        ArtImage("SFX label", audio, "label_sfx_volume", 0, 84);
        menu.sfxMinus = ArtButton("SFX minus", audio, "btn_minus", -86, 96);
        menu.sfx = MenuSlider("SFX slider", audio, 101);
        menu.sfxPlus = ArtButton("SFX plus", audio, "btn_plus", 86, 96);
        menu.audioBack = ArtButton("Back", audio, "btn_back", 0, 128);

        var leave = MenuPage("Main menu page", root, "panel_main_menu");
        menu.mainMenuPage = leave.gameObject;
        menu.mainMenuYes = ArtButton("Yes", leave, "btn_yes", -46, 50);
        menu.mainMenuNo = ArtButton("No", leave, "btn_no", 46, 50);

        var quit = MenuPage("Quit page", root, "panel_quit_game");
        menu.quitPage = quit.gameObject;
        menu.quitYes = ArtButton("Yes", quit, "btn_yes", -46, 50);
        menu.quitNo = ArtButton("No", quit, "btn_no", 46, 50);

        resume.gameObject.SetActive(false); audio.gameObject.SetActive(false);
        leave.gameObject.SetActive(false); quit.gameObject.SetActive(false);
        return menu;
    }

    // Replaces only the pause menu in the saved prefab, leaving the rest of the HUD as it is.
    [MenuItem("Tools/Little Prince/UI/Rebuild Pause Menu")]
    public static void RebuildPauseMenu()
    {
        var canvas = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var hud = canvas.GetComponent<LevelHUD>();
            var old = hud.pause;
            var pause = Pause(canvas.transform);
            pause.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
            pause.controlsCard = hud.controlsCard;
            pause.gear = old.gear; pause.gearHover = old.gearHover;
            Anchor((RectTransform)pause.gear.transform, Vector2.one, new Vector2(-16, -14), GearSize);
            hud.pause = pause;
            Object.DestroyImmediate(old.gameObject);
            PrefabUtility.SaveAsPrefabAsset(canvas, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(canvas); }
    }

    static void ImportPauseArt()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PauseArt.TrimEnd('/') }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
    }

    static Sprite PauseSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(PauseArt + name + ".png");

    static Image ArtImage(string name, Transform parent, string sprite, float x, float top)
    {
        var art = PauseSprite(sprite);
        var rect = Rect(name, parent); Anchor(rect, new Vector2(.5f, 1), new Vector2(x, -top) * MenuPixel, art.rect.size * MenuPixel);
        var image = rect.gameObject.AddComponent<Image>(); image.raycastTarget = false; image.sprite = art;
        return image;
    }

    static RectTransform MenuPage(string name, Transform parent, string panelSprite)
    {
        var art = PauseSprite(panelSprite);
        var rect = Rect(name, parent); Anchor(rect, new Vector2(.5f, .5f), Vector2.zero, art.rect.size * MenuPixel);
        var image = rect.gameObject.AddComponent<Image>(); image.raycastTarget = false; image.sprite = art;
        return rect;
    }

    static Button ArtButton(string name, Transform parent, string sprite, float x, float top)
    {
        var image = ArtImage(name, parent, sprite, x, top); image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = image;
        image.gameObject.AddComponent<MenuButtonHover>();
        return button;
    }

    // Same track, fill and gold handle as the main menu's volume slider.
    static Slider MenuSlider(string name, Transform parent, float top)
    {
        var rect = Rect(name, parent); Anchor(rect, new Vector2(.5f, 1), new Vector2(0, -top) * MenuPixel, new Vector2(136, 12) * MenuPixel);
        rect.gameObject.AddComponent<Image>().color = new Color(.33f, .24f, .16f);
        var inset = Rect("Track inset", rect); Stretch(inset, 2 * MenuPixel); Solid(inset, new Color(.76f, .63f, .38f));
        var area = Rect("Fill area", inset); Stretch(area);
        var fill = Rect("Fill", area); Stretch(fill); Solid(fill, new Color(.91f, .52f, .19f));
        var handleArea = Rect("Handle area", rect); Stretch(handleArea);
        handleArea.offsetMin = new Vector2(6 * MenuPixel, 0); handleArea.offsetMax = new Vector2(-6 * MenuPixel, 0);
        var handle = Rect("Handle", handleArea); handle.anchorMin = handle.anchorMax = new Vector2(0, .5f); handle.sizeDelta = new Vector2(12, 16) * MenuPixel;
        var grip = handle.gameObject.AddComponent<Image>(); grip.color = new Color(.38f, .27f, .16f);
        var gold = Rect("Gold", handle); Anchor(gold, new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 12) * MenuPixel); Solid(gold, new Color(1, .79f, .37f));
        var shine = Rect("Highlight", handle); Anchor(shine, new Vector2(.5f, .5f), new Vector2(-1, 0) * MenuPixel, new Vector2(2, 7) * MenuPixel); Solid(shine, new Color(1, .94f, .68f));
        var slider = rect.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None; slider.targetGraphic = grip;
        slider.fillRect = fill; slider.handleRect = handle; slider.minValue = 0; slider.maxValue = 1;
        rect.gameObject.AddComponent<MenuButtonHover>();
        return slider;
    }

    static void Solid(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
    }

    // Chapter card that opens the level: small gold chapter number over the large chapter name.
    static void Title(LevelHUD hud, Transform parent)
    {
        var rect = Rect("Chapter title", parent); Anchor(rect, new Vector2(.5f, .5f), new Vector2(0, 130), new Vector2(1000, 0));
        hud.titleGroup = rect.gameObject.AddComponent<CanvasGroup>(); hud.titleGroup.blocksRaycasts = false;
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = 6; layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        rect.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        hud.titleNumber = Text("Chapter number", rect, TextSize * 2, Gold, TextAlignmentOptions.Center);
        hud.titleName = Text("Chapter name", rect, TextSize * 3, Cream, TextAlignmentOptions.Center);
        hud.titleNumber.fontSharedMaterial = hud.titleName.fontSharedMaterial = shadowText;
        var flourish = Rect("Flourish", rect); flourish.gameObject.AddComponent<LayoutElement>().preferredHeight = 21;
        var row = flourish.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 10; row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = false; row.childForceExpandWidth = false;
        for (int i = 0; i < 3; i++)
        {
            var pip = Rect("Pip", flourish); pip.sizeDelta = Vector2.one * (i == 1 ? 21 : 15);
            var image = pip.gameObject.AddComponent<Image>(); image.sprite = i == 1 ? pipFull : pipEmpty; image.color = i == 1 ? Color.white : Gold; image.raycastTarget = false;
        }
    }

    static ProgressPips Pips(string name, Transform parent, Color aheadTint)
    {
        var rect = Rect(name, parent);
        var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 6; row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 21;
        var pips = rect.gameObject.AddComponent<ProgressPips>();
        pips.reachedSprite = pipFull; pips.aheadSprite = pipEmpty; pips.aheadTint = aheadTint;
        pips.pips = new Image[12]; // room for longer levels; Set() shows only as many as the level has
        for (int i = 0; i < pips.pips.Length; i++)
        {
            var pip = Rect("Pip " + (i + 1), rect);
            var size = pip.gameObject.AddComponent<LayoutElement>(); size.preferredWidth = size.preferredHeight = 7 * PixelScale;
            pips.pips[i] = pip.gameObject.AddComponent<Image>(); pips.pips[i].sprite = pipEmpty; pips.pips[i].raycastTarget = false;
            pip.gameObject.SetActive(false);
        }
        return pips;
    }

    static TravellerArrow Arrow(string name, Transform parent)
    {
        var root = Rect(name, parent); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f); root.sizeDelta = new Vector2(52, 52);
        var marker = root.gameObject.AddComponent<TravellerArrow>();
        marker.group = root.gameObject.AddComponent<CanvasGroup>(); marker.group.alpha = 0; marker.group.blocksRaycasts = false;
        marker.pointer = Rect("Pointer", root); marker.pointer.sizeDelta = Vector2.zero;
        var tip = Rect("Arrow", marker.pointer); tip.anchoredPosition = new Vector2(34, 0); tip.sizeDelta = new Vector2(4, 7) * PixelScale;
        marker.arrow = tip.gameObject.AddComponent<Image>(); marker.arrow.sprite = arrowTip; marker.arrow.raycastTarget = false;
        var frame = Rect("Frame", root); Stretch(frame);
        marker.frame = Sliced(frame, outline, Color.white);
        var picture = Rect("Portrait", frame); Stretch(picture, 8);
        marker.portrait = picture.gameObject.AddComponent<Image>(); marker.portrait.preserveAspect = true; marker.portrait.raycastTarget = false;
        return marker;
    }

    // Text material with a hard one-pixel drop shadow, for text that sits straight on the night sky.
    static Material ShadowMaterial()
    {
        const string path = Root + "/Fonts/PixelifySans SDF - Shadow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(font.material); AssetDatabase.CreateAsset(material, path); }
        material.CopyPropertiesFromMaterial(font.material);
        material.shaderKeywords = font.material.shaderKeywords;
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, Ink);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.8f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, .2f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Color Diamond(int x, int y, Color line, Color fill)
    {
        int distance = Mathf.Abs(x - 3) + Mathf.Abs(y - 3);
        return distance > 3 ? Color.clear : distance == 3 ? line : fill;
    }

    // The main menu's settings button art (gear over its caption), pinned to the top-right corner.
    static Button GearButton(Transform parent)
    {
        var rect = Rect("Settings gear", parent); Anchor(rect, Vector2.one, new Vector2(-16, -14), GearSize);
        var image = rect.gameObject.AddComponent<Image>(); image.preserveAspect = true;
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/btn_settings.png");
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None }; // Esc / Start already covers keyboard and gamepad
        var colors = button.colors; colors.highlightedColor = colors.selectedColor = Color.white; colors.pressedColor = new Color(.8f, .8f, .8f); button.colors = colors;
        rect.gameObject.AddComponent<MenuButtonHover>();
        return button;
    }

    static Button MenuButton(string text, Transform parent)
    {
        var rect = Rect(text, parent);
        var cap = Sliced(rect, key, Color.white); cap.raycastTarget = true;
        var size = rect.gameObject.AddComponent<LayoutElement>(); size.preferredHeight = 46; size.preferredWidth = 240;
        var button = rect.gameObject.AddComponent<Button>(); button.transition = Selectable.Transition.None; button.targetGraphic = cap;
        var label = Text(text + " label", rect, TextSize, Cream, TextAlignmentOptions.Center); Stretch((RectTransform)label.transform, 2);
        label.text = text; label.textWrappingMode = TextWrappingModes.NoWrap;
        var look = rect.gameObject.AddComponent<PixelButton>();
        look.cap = cap; look.label = label; look.normalSprite = key; look.selectedSprite = outline;
        look.normalText = Cream; look.selectedText = Ink; look.selectedTint = Gold;
        return button;
    }

    static ControlsCard Card(Transform parent)
    {
        var root = Rect("Controls card", parent); Anchor(root, new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(900, 0));
        Sliced(root, panel, Color.white);
        var card = root.gameObject.AddComponent<ControlsCard>();
        card.group = root.gameObject.AddComponent<CanvasGroup>(); card.group.alpha = 0;
        var layout = root.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(40, 40, 18, 26); layout.spacing = 10;
        layout.childAlignment = TextAnchor.UpperCenter; layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        root.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        Text("Title", root, TextSize * 2, Ink, TextAlignmentOptions.Center).text = "CONTROLS";
        card.subtitle = Text("Subtitle", root, TextSize, Muted, TextAlignmentOptions.Center);
        var columns = Rect("Columns", root);
        var row = columns.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 40; row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = true;
        var rowSize = columns.gameObject.AddComponent<LayoutElement>(); rowSize.preferredWidth = 820; rowSize.preferredHeight = 128;
        card.prince = Column("Prince", columns);
        card.fox = Column("Fox", columns);
        card.notes = Text("Shared notes", root, TextSize, Ink, TextAlignmentOptions.Center);
        card.footer = Text("Footer", root, TextSize, Muted, TextAlignmentOptions.Center);
        card.back = MenuButton("Back", root);
        return card;
    }

    static ControlsCard.Column Column(string name, Transform parent)
    {
        var rect = Rect(name + " column", parent);
        var column = new ControlsCard.Column();
        var frame = Rect("Portrait frame", rect); frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0, 1);
        frame.anchoredPosition = Vector2.zero; frame.sizeDelta = new Vector2(96, 96); Sliced(frame, key, Color.white);
        var picture = Rect("Portrait", frame); Stretch(picture, 8);
        column.portrait = picture.gameObject.AddComponent<Image>(); column.portrait.preserveAspect = true; column.portrait.raycastTarget = false;
        var tag = Rect("Name tag", rect); tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(0, 1);
        tag.anchoredPosition = new Vector2(112, 0); tag.sizeDelta = new Vector2(120, 30);
        column.tag = Sliced(tag, outline, Color.white);
        column.name = Text("Name", tag, TextSize, Ink, TextAlignmentOptions.Center); Stretch((RectTransform)column.name.transform, 2);
        column.name.fontStyle = FontStyles.UpperCase;
        column.controls = Text("Controls", rect, TextSize, Ink, TextAlignmentOptions.TopLeft);
        var controls = (RectTransform)column.controls.transform; Stretch(controls);
        controls.offsetMin = new Vector2(112, 0); controls.offsetMax = new Vector2(0, -40);
        column.controls.textWrappingMode = TextWrappingModes.NoWrap; column.controls.lineSpacing = 8;
        return column;
    }

    static TextMeshProUGUI Pill(string name, Transform parent, Vector2 anchor, Vector2 position, float size, float alpha, out CanvasGroup group)
    {
        var rect = Rect(name, parent); Anchor(rect, anchor, position, Vector2.zero);
        Sliced(rect, key, new Color(1, 1, 1, alpha));
        var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>(); row.padding = new RectOffset(18, 18, 8, 11); row.childControlWidth = row.childControlHeight = true;
        var fit = rect.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        group = rect.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
        var text = Text(name + " text", rect, size, Cream, TextAlignmentOptions.Center); text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.layer = 5;
        obj.transform.SetParent(parent, false); return (RectTransform)obj.transform;
    }
    static void Stretch(RectTransform rect, float inset = 0) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.one * inset; rect.offsetMax = -Vector2.one * inset; }
    static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size) { rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; }
    static Image Sliced(RectTransform rect, Sprite sprite, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1 / PixelScale; image.color = color; image.raycastTarget = false; return image;
    }
    static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.color = color; text.alignment = align; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal; return text;
    }

    // Rounded pixel frame: outline ring with clipped corners around a fill.
    static Color Frame(int x, int y, int n, Color line, Color fill)
    {
        bool edgeX = x == 0 || x == n - 1, edgeY = y == 0 || y == n - 1;
        if (edgeX && edgeY) return Color.clear;
        return edgeX || edgeY ? line : fill;
    }
    static Sprite Tail()
    {
        // Downward triangle, 7 x 4 pixels, outlined like the frames.
        return PixelSprite("tail", 7, 0, (x, y) =>
        {
            int distance = Mathf.Abs(x - 3);
            if (distance > 3 - y) return Color.clear;
            return distance == 3 - y ? Ink : Color.white;
        }, 4);
    }
    static Sprite PixelSprite(string name, int width, int border, System.Func<int, int, Color> pixel, int height = 0)
    {
        if (height == 0) height = width;
        string path = Root + "/Sprites/" + name + ".png";
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) texture.SetPixel(x, height - 1 - y, pixel(x, y));
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
        importer.spriteBorder = new Vector4(border, border, border, border); importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
}
