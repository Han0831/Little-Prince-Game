using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Plays the opening cutscene after START, then loads the first level.
// Uses the VideoPlayer if it has a clip, otherwise the PlayableDirector (Timeline) if it has an asset.
// With neither assigned it goes straight on to the next scene.
public class IntroCutscene : MonoBehaviour
{
    [Tooltip("Scene loaded when the cutscene ends or is skipped")]
    [SerializeField] private string nextScene = "Testing";
    [SerializeField] private float fadeDuration = 0.5f;
    [Tooltip("Ignore skip input for this long so the START press does not skip immediately")]
    [SerializeField] private float skipDelay = 0.5f;

    [Header("References")]
    [SerializeField] private VideoPlayer video;
    [SerializeField] private PlayableDirector director;
    [SerializeField] private Image fade;
    [SerializeField] private GameObject skipHint;

    private enum Mode { None, Video, Timeline }

    private Mode mode;
    private bool started;
    private bool finished;
    private float time;

    private float fadeFrom, fadeTo, fadeT;
    private System.Action fadeDone;
    private bool fading;

    void Start()
    {
        if (video != null && video.clip != null) mode = Mode.Video;
        else if (director != null && director.playableAsset != null) mode = Mode.Timeline;
        else mode = Mode.None;

        if (skipHint != null) skipHint.SetActive(false);
        SetFadeAlpha(1f);

        switch (mode)
        {
            case Mode.Video:
                video.isLooping = false;
                video.loopPointReached += OnVideoEnd;
                // Wait until the first frame is ready so the fade does not reveal a blank screen
                video.prepareCompleted += OnVideoPrepared;
                video.Prepare();
                break;
            case Mode.Timeline:
                director.extrapolationMode = DirectorWrapMode.None;
                director.stopped += OnDirectorStopped;
                BeginPlayback();
                break;
            default:
                Finish();
                break;
        }
    }

    void OnDestroy()
    {
        if (video != null)
        {
            video.loopPointReached -= OnVideoEnd;
            video.prepareCompleted -= OnVideoPrepared;
        }
        if (director != null)
            director.stopped -= OnDirectorStopped;
    }

    private void OnVideoPrepared(VideoPlayer vp)
    {
        BeginPlayback();
    }

    private void BeginPlayback()
    {
        if (mode == Mode.Video) video.Play();
        else director.Play();

        started = true;
        FadeTo(0f, null);
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        Finish();
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        Finish();
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;
        if (skipHint != null) skipHint.SetActive(false);

        FadeTo(1f, () =>
        {
            if (video != null) video.Stop();
            LoadNext();
        });
    }

    private void LoadNext()
    {
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError("IntroCutscene: scene \"" + nextScene + "\" not found in Build Settings");
            return;
        }
        SceneManager.LoadScene(nextScene);
    }

    // ---- Skip ----

    private static bool SkipPressed()
    {
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        Mouse mouse = Mouse.current;

        return (kb != null && (kb.escapeKey.wasPressedThisFrame ||
                               kb.enterKey.wasPressedThisFrame ||
                               kb.numpadEnterKey.wasPressedThisFrame ||
                               kb.spaceKey.wasPressedThisFrame)) ||
               (pad != null && (pad.buttonSouth.wasPressedThisFrame ||
                                pad.startButton.wasPressedThisFrame)) ||
               (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    // ---- Fade ----

    private void SetFadeAlpha(float alpha)
    {
        if (fade == null) return;
        Color c = fade.color;
        c.a = alpha;
        fade.color = c;
    }

    private void FadeTo(float target, System.Action onDone)
    {
        fadeFrom = fade != null ? fade.color.a : target;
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
        if (video != null && mode == Mode.Video && fadeTo > fadeFrom)
        {
            SetVideoVolume(1f - k);
        }
        if (fadeT >= 1f)
        {
            fading = false;
            System.Action done = fadeDone;
            fadeDone = null;
            done?.Invoke();
        }
    }

    // AudioSource output goes through the AudioListener, so the menu's master volume applies to it
    private void SetVideoVolume(float volume)
    {
        if (video.audioOutputMode == VideoAudioOutputMode.AudioSource)
        {
            AudioSource source = video.GetTargetAudioSource(0);
            if (source != null) source.volume = volume;
        }
        else
        {
            video.SetDirectAudioVolume(0, volume);
        }
    }

    // ---- Update ----

    void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        UpdateFade(dt);

        if (!started || finished) return;

        if (time >= skipDelay)
        {
            if (skipHint != null && !skipHint.activeSelf) skipHint.SetActive(true);
            if (SkipPressed()) Finish();
        }
    }
}
