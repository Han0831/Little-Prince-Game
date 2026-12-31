using System.Collections;
using System.Collections.Generic;
using LittlePrince.Level01;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LittlePrince.UI
{
    // Shared in-level HUD. A level session only reports what happened; every string comes from LevelUIConfig.
    public class LevelHUD : MonoBehaviour
    {
        public LevelUIConfig config;
        public CanvasGroup hintGroup, toastGroup, gameplayGroup;
        public TextMeshProUGUI hintLabel, toastLabel, checkpointLabel, credits;
        public CanvasGroup titleGroup, checkpointGroup;
        // Hint and checkpoint bar step aside a few seconds after the travellers set off,
        // and come back on a new section, a save, a regroup, or when both stand still for a while.
        public float chromeLinger = 4f, idleReveal = 8f;
        public TextMeshProUGUI titleNumber, titleName;
        public float titleSeconds = 3f;
        public ProgressPips progress;
        public TravellerArrow princeArrow, foxArrow;
        public PauseMenu pause;
        public ControlsCard controlsCard;
        public float introSeconds = 12f, introWalkDistance = 1.5f;
        public HUDPrompt promptTemplate;
        public RectTransform promptLayer;
        public CanvasGroup fade;
        public Vector2 promptOffset = new Vector2(0, 18);

        readonly Dictionary<MonoBehaviour, HUDPrompt> prompts = new Dictionary<MonoBehaviour, HUDPrompt>();
        readonly List<MonoBehaviour> sources = new List<MonoBehaviour>();
        PlayerController prince, fox;
        string shownHint, pendingHint;
        float toastUntil, nextScan, titleUntil;
        bool introPending, travelling;
        float chromeUntil, lastMoved;
        int shownCheckpoint = -1;
        bool gameplayVisible = true;

        void Awake()
        {
            hintGroup.alpha = toastGroup.alpha = titleGroup.alpha = 0;
            promptTemplate.gameObject.SetActive(false);
            fade.alpha = 0;
            credits.gameObject.SetActive(false);
            if (config != null)
            {
                credits.text = config.credits;
                pause.config = config;
                controlsCard.Configure(config);
            }
        }

        void Start()
        {
            if (config == null || string.IsNullOrEmpty(config.chapterName)) return;
            titleNumber.text = config.chapterNumber;
            titleName.text = config.chapterName;
            // Game time, so the seconds spent loading the scene don't eat the title.
            titleUntil = Time.time + titleSeconds;
        }

        bool TitleShowing => Time.time < titleUntil;

        public void BindTraveller(CharacterRole role, PlayerController actor)
        {
            var input = actor != null ? actor.GetComponent<PlayerInput>() : null;
            if (role == CharacterRole.Prince) prince = actor;
            else fox = actor;
            controlsCard.Bind(role, role == CharacterRole.Prince ? config.prince : config.fox, input);
            nextScan = 0;
            Wake();
        }

        public void SetHint(string text)
        {
            if (text == pendingHint) return;
            pendingHint = text;
            Wake();
        }

        public void Toast(string text, float seconds = 2.5f)
        {
            toastLabel.text = text;
            toastUntil = Time.time + seconds;
        }

        public void ClearToast() { toastUntil = 0; }

        public void SetCheckpoint(int index, int total)
        {
            checkpointLabel.text = config.regroup;
            if (index != shownCheckpoint) { shownCheckpoint = index; Wake(); }
            progress.Set(index, total);
        }

        // Non-blocking world sign: it stays at the starting area until dismissed.
        public void ShowControlsIntro()
        {
            // The chapter title opens the level; the controls card follows once it has faded.
            if (TitleShowing) { introPending = true; return; }
            controlsCard.Show(true, config.welcome, config.introFooter);
        }

        // Bring the hint and checkpoint bar back for a few seconds.
        public void Wake()
        {
            chromeUntil = Mathf.Max(chromeUntil, Time.time + chromeLinger);
        }

        public void SetGameplayVisible(bool visible) { gameplayVisible = visible; }

        public IEnumerator FadeOut(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { fade.alpha = t / seconds; yield return null; }
            fade.alpha = 1;
        }

        void Update()
        {
            // Swap hint text only while the panel is hidden, so it never pops mid-read.
            bool swapping = pendingHint != shownHint;
            // The controls card sits where the hint does, so the hint steps aside while it is up.
            bool moving = Moving(prince) || Moving(fox);
            if (moving) { if (!travelling) { travelling = true; chromeUntil = Time.time + chromeLinger; } lastMoved = Time.time; }
            else if (travelling && Time.time - lastMoved > idleReveal && Time.time >= chromeUntil) Wake();
            bool chrome = !travelling || Time.time < chromeUntil;
            checkpointGroup.alpha = Mathf.MoveTowards(checkpointGroup.alpha, chrome ? 1 : 0, Time.unscaledDeltaTime * 3f);
            bool hideHint = !chrome || swapping || string.IsNullOrEmpty(shownHint) || controlsCard.IntroOnScreen || (controlsCard.Visible && !controlsCard.Intro) || titleGroup.alpha > 0;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hideHint ? 0 : 1, Time.unscaledDeltaTime * 4f);
            if (swapping && hintGroup.alpha <= 0) { shownHint = pendingHint; hintLabel.text = shownHint; }
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, Time.time < toastUntil ? 1 : 0, Time.deltaTime * 4f);
            gameplayGroup.alpha = Mathf.MoveTowards(gameplayGroup.alpha, gameplayVisible ? 1 : 0, Time.deltaTime * 2f);
            credits.gameObject.SetActive(!gameplayVisible && !string.IsNullOrEmpty(credits.text));
            titleGroup.alpha = Mathf.MoveTowards(titleGroup.alpha, TitleShowing ? 1 : 0, Time.deltaTime * 1.5f);
            if (introPending && !TitleShowing && titleGroup.alpha <= 0) { introPending = false; ShowControlsIntro(); }
        }

        static bool Moving(PlayerController actor)
        {
            // Walking, jumping or riding up counts; settling onto the ground after a spawn does not.
            if (actor == null || !actor.TryGetComponent<Rigidbody2D>(out var body)) return false;
            return Mathf.Abs(body.linearVelocity.x) > .5f || body.linearVelocity.y > .5f;
        }

        void LateUpdate()
        {
            if (Time.time >= nextScan) Scan();
            var view = Camera.main;
            bool tracking = gameplayVisible && !pause.IsOpen;
            princeArrow.Track(prince != null ? prince.transform : null, view, promptLayer, config.prince, tracking);
            foxArrow.Track(fox != null ? fox.transform : null, view, promptLayer, config.fox, tracking);
            foreach (var source in sources)
            {
                if (source == null) continue;
                var prompt = (IHUDPromptSource)source;
                var actor = prompt.PromptRole == CharacterRole.Prince ? prince : fox;
                var info = prompt.PromptRole == CharacterRole.Prince ? config.prince : config.fox;
                var bubble = Bubble(source);
                bubble.Wanted = gameplayVisible && view != null && actor != null && source.isActiveAndEnabled && prompt.PromptAvailable(actor);
                if (!bubble.Wanted && bubble.group.alpha <= 0) continue;
                if (bubble.Wanted) bubble.Set(KeyFor(actor.GetComponent<PlayerInput>(), prompt.PromptAction), prompt.PromptVerb, info.accent);
                Vector2 screen = view.WorldToScreenPoint(prompt.PromptAnchor);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(promptLayer, screen, null, out var local);
                var rect = promptLayer.rect;
                local.x = Mathf.Clamp(local.x, rect.xMin + 90, rect.xMax - 90);
                local.y = Mathf.Clamp(local.y, rect.yMin + 140, rect.yMax - 130);
                ((RectTransform)bubble.transform).anchoredPosition = local + promptOffset;
            }
        }

        void Scan()
        {
            nextScan = Time.time + 1f;
            sources.Clear();
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour is IHUDPromptSource) sources.Add(behaviour);
            var stale = new List<MonoBehaviour>();
            foreach (var pair in prompts) if (pair.Key == null) { Destroy(pair.Value.gameObject); stale.Add(pair.Key); }
            foreach (var key in stale) prompts.Remove(key);
        }

        HUDPrompt Bubble(MonoBehaviour source)
        {
            if (prompts.TryGetValue(source, out var bubble)) return bubble;
            bubble = Instantiate(promptTemplate, promptLayer);
            bubble.name = "Prompt · " + source.name;
            bubble.group.alpha = 0;
            bubble.gameObject.SetActive(true);
            prompts[source] = bubble;
            return bubble;
        }

        // Display name of an action's key for this player's own control scheme, e.g. "E" or "Left/Right".
        public static string KeyFor(PlayerInput input, string actionName)
        {
            var action = input != null && input.actions != null ? input.actions.FindAction(actionName) : null;
            if (action == null) return "?";
            string text = action.GetBindingDisplayString(InputBinding.MaskByGroup(input.currentControlScheme));
            if (string.IsNullOrEmpty(text)) text = action.GetBindingDisplayString();
            // Composite moves read like "/A/ /D" when some parts are unbound; keep only the bound keys.
            var keys = text.Replace(" Arrow", "").Split('/');
            return string.Join("/", System.Array.FindAll(keys, k => k.Trim().Length > 0)).Trim();
        }
    }
}
