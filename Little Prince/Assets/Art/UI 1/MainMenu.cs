using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Port of PlayCanvas mainMenu.js: buttons, hover scale, settings panel, fade, quality / volume persistence.
public class MainMenu : MonoBehaviour
{
    private const string QualityKey = "littlePrince.quality";
    private const string VolumeKey = "littlePrince.volume";

    [Tooltip("Scene loaded after START. Leave empty to stay on the black screen.")]
    [SerializeField] private string gameScene = "Intro";
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float hoverScale = 1.06f;
    [Tooltip("Scale amplitude of the START button breathing once the intro has finished")]
    [SerializeField] private float startPulse = 0.03f;

    [Header("References")]
    [SerializeField] private MenuAnimation menuAnimation;
    [SerializeField] private Image fade;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private AudioSource music;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button fullscreenButton;
    [SerializeField] private Button qualityButton;
    [SerializeField] private Button settingsBackButton;

    [Header("Settings Labels")]
    [SerializeField] private Sprite fullscreenOffSprite;
    [SerializeField] private Sprite fullscreenOnSprite;
    [SerializeField] private Sprite qualityHighSprite;
    [SerializeField] private Sprite qualityLowSprite;

    [Header("Volume")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeText;
    [SerializeField] private GameObject volumeFill;

    private class ButtonInfo
    {
        public Button button;
        public MenuButtonHover hover;
        public float scale = 1f;
    }

    private readonly List<ButtonInfo> buttons = new List<ButtonInfo>();
    private ButtonInfo startInfo;

    private bool introDone;
    private bool busy;
    private bool highQuality;
    private bool lastFullscreen;
    private float time;
    private float pulseStart;
    private float musicVolume;
    private bool fadingMusic;

    private float fadeFrom, fadeTo, fadeT;
    private System.Action fadeDone;
    private bool fading;

    void Start()
    {
        musicVolume = music != null ? music.volume : 0f;

        // Input stays locked until menuAnimation has finished the intro
        introDone = menuAnimation == null || menuAnimation.IsIntroDone;
        if (menuAnimation != null)
            menuAnimation.IntroDone += OnIntroDone;

        startInfo = BindButton(startButton, StartGame);
        BindButton(settingsButton, OpenSettings);
        BindButton(fullscreenButton, ToggleFullscreen);
        BindButton(qualityButton, ToggleQuality);
        BindButton(settingsBackButton, CloseSettings);

        // Settings state
        highQuality = PlayerPrefs.GetString(QualityKey, "high") != "low";
        ApplyQuality();
        SetupVolume();
        lastFullscreen = Screen.fullScreen;
        UpdateFullscreenLabel();

        settingsPanel.SetActive(false);

        // Fade in from black
        SetFadeAlpha(1f);
        FadeTo(0f, null);
    }

    void OnDestroy()
    {
        if (menuAnimation != null)
            menuAnimation.IntroDone -= OnIntroDone;
    }

    private void OnIntroDone()
    {
        introDone = true;
        pulseStart = time;
    }

    private bool CanInteract()
    {
        return introDone && !busy;
    }

    private ButtonInfo BindButton(Button button, System.Action handler)
    {
        if (button == null)
        {
            Debug.LogWarning("MainMenu: button not assigned");
            return null;
        }

        var info = new ButtonInfo
        {
            button = button,
            hover = button.GetComponent<MenuButtonHover>()
        };
        buttons.Add(info);

        button.onClick.AddListener(() =>
        {
            if (!CanInteract()) return;
            handler();
        });
        return info;
    }

    // ---- Actions ----

    private void StartGame()
    {
        if (busy) return;
        busy = true;
        fade.raycastTarget = true; // block further clicks during the transition
        EventSystem.current?.SetSelectedGameObject(null);

        fadingMusic = true; // menu music fades out together with the screen
        FadeTo(1f, () =>
        {
            fadingMusic = false;
            if (music != null) music.Stop();

            // No game scene yet: stay on the black screen
            if (!string.IsNullOrEmpty(gameScene))
                LoadScene(gameScene);
        });
    }

    private void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("MainMenu: scene \"" + sceneName + "\" not found in Build Settings");
            busy = false;
            fade.raycastTarget = false;
            FadeTo(0f, null);
            return;
        }
        SceneManager.LoadScene(sceneName);
    }

    private void OpenSettings()
    {
        settingsPanel.SetActive(true);
        ResetHover();
        // Give keyboard / gamepad users a starting point inside the card
        EventSystem.current?.SetSelectedGameObject(fullscreenButton.gameObject);
    }

    private void CloseSettings()
    {
        settingsPanel.SetActive(false);
        ResetHover();
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void ResetHover()
    {
        foreach (ButtonInfo b in buttons)
        {
            if (b.hover != null) b.hover.ResetHover();
        }
    }

    private void ToggleFullscreen()
    {
        if (Screen.fullScreen)
        {
            Screen.fullScreenMode = FullScreenMode.Windowed;
        }
        else
        {
            Resolution native = Screen.currentResolution;
            Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
        }
    }

    private void UpdateFullscreenLabel()
    {
        SetButtonSprite(fullscreenButton, Screen.fullScreen ? fullscreenOnSprite : fullscreenOffSprite);
    }

    private void ToggleQuality()
    {
        highQuality = !highQuality;
        ApplyQuality();
        PlayerPrefs.SetString(QualityKey, highQuality ? "high" : "low");
        PlayerPrefs.Save();
    }

    private void ApplyQuality()
    {
        QualityRenderScale.Apply(highQuality ? 1f : 0.75f);
        SetButtonSprite(qualityButton, highQuality ? qualityHighSprite : qualityLowSprite);
    }

    private static void SetButtonSprite(Button button, Sprite sprite)
    {
        if (button != null && sprite != null)
        {
            ((Image)button.targetGraphic).sprite = sprite;
        }
    }

    // ---- Master volume ----

    private void SetupVolume()
    {
        float value = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        volumeSlider.SetValueWithoutNotify(value);
        ApplyVolume(value);
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
    }

    private void OnVolumeChanged(float value)
    {
        ApplyVolume(value);
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
    }

    private void ApplyVolume(float value)
    {
        value = Mathf.Clamp01(value);
        AudioListener.volume = value;
        volumeText.text = Mathf.RoundToInt(value * 100f) + "%";
        volumeFill.SetActive(value > 0f);
    }

    // ---- Fade ----

    private void SetFadeAlpha(float alpha)
    {
        Color c = fade.color;
        c.a = alpha;
        fade.color = c;
    }

    private void FadeTo(float target, System.Action onDone)
    {
        fadeFrom = fade.color.a;
        fadeTo = target;
        fadeT = 0f;
        fadeDone = onDone;
        fading = true;
    }

    private void UpdateFade(float dt)
    {
        if (!fading) return;

        fadeT = Mathf.Min(1f, fadeT + dt / Mathf.Max(0.01f, fadeDuration));
        float k = fadeT * fadeT * (3f - 2f * fadeT);
        SetFadeAlpha(Mathf.Lerp(fadeFrom, fadeTo, k));
        if (fadingMusic && music != null)
        {
            music.volume = musicVolume * (1f - k);
        }
        if (fadeT >= 1f)
        {
            fading = false;
            System.Action done = fadeDone;
            fadeDone = null;
            done?.Invoke();
        }
    }

    // ---- Input ----

    private void HandleKeys()
    {
        if (!CanInteract()) return;

        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;

        bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) ||
                    (pad != null && pad.buttonEast.wasPressedThisFrame);
        bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame ||
                                       kb.numpadEnterKey.wasPressedThisFrame ||
                                       kb.spaceKey.wasPressedThisFrame)) ||
                       (pad != null && (pad.buttonSouth.wasPressedThisFrame ||
                                        pad.startButton.wasPressedThisFrame));

        if (back && settingsPanel.activeSelf)
        {
            CloseSettings();
        }
        // A selected UI element handles submit itself, so only start when nothing is selected
        else if (confirm && !settingsPanel.activeSelf &&
                 (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null))
        {
            StartGame();
        }
    }

    // ---- Update ----

    void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        UpdateFade(dt);
        HandleKeys();

        if (Screen.fullScreen != lastFullscreen)
        {
            lastFullscreen = Screen.fullScreen;
            UpdateFullscreenLabel();
        }

        float k = Mathf.Min(1f, dt * 14f);
        foreach (ButtonInfo b in buttons)
        {
            bool hovered = b.hover != null && b.hover.Hovered;
            float target = hovered ? hoverScale : 1f;
            b.scale += (target - b.scale) * k;
            float s = b.scale;
            // START breathes gently while idle to draw the eye
            if (b == startInfo && introDone && !hovered && !busy)
            {
                s *= 1f + startPulse * Mathf.Sin((time - pulseStart) * 3f);
            }
            b.button.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}

// Sets URP render scale at runtime. In the editor the original value is restored when play mode
// ends, so toggling quality does not dirty the pipeline asset on disk.
public static class QualityRenderScale
{
    private static float? original;

    public static void Apply(float scale)
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;

        if (original == null)
        {
            original = urp.renderScale;
#if UNITY_EDITOR
            Application.quitting += Restore;
#endif
        }
        urp.renderScale = scale;
    }

#if UNITY_EDITOR
    private static void Restore()
    {
        Application.quitting -= Restore;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null && original != null) urp.renderScale = original.Value;
        original = null;
    }
#endif
}
