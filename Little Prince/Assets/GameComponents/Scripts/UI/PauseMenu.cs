using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // Esc / Start pause menu shared by every level, drawn with the main menu's art.
    // Settings -> Resume (continue or return to the last checkpoint), Main Menu and Quit Game (both confirmed), Audio Settings.
    // The level session supplies Regroup and CanPause.
    public class PauseMenu : MonoBehaviour
    {
        const float VolumeStep = .1f;

        public CanvasGroup group;
        public GameObject mainPage, resumePage, audioPage, mainMenuPage, quitPage;
        public Button close, resume, mainMenu, quit, audioSettings;
        public Button continueGame, checkpoint, resumeBack;
        public Button audioBack, bgmMinus, bgmPlus, sfxMinus, sfxPlus;
        public Slider bgm, sfx;
        public Button mainMenuYes, mainMenuNo, quitYes, quitNo;
        public Button gear;               // top-right shortcut, same art as the main menu's settings button
        public MenuButtonHover gearHover;
        public float hoverScale = 1.06f;  // same response as the main menu's buttons
        public ControlsCard controlsCard;
        public LevelUIConfig config;

        public Action Regroup;
        public Func<bool> CanPause;
        public bool IsOpen { get; private set; }

        readonly System.Collections.Generic.List<PlayerInput> silenced = new System.Collections.Generic.List<PlayerInput>();
        MenuButtonHover[] hovers;
        Selectable returnFocus;
        float resumeScale = 1;

        void Awake()
        {
            EnsureEventSystem(); // the top-right gear is clickable during play, not only while paused
            hovers = group.GetComponentsInChildren<MenuButtonHover>(true);
            group.alpha = 0;
            group.blocksRaycasts = group.interactable = false;

            gear.onClick.AddListener(() => { if (!IsOpen && (CanPause == null || CanPause())) Open(); });
            close.onClick.AddListener(Close);
            resume.onClick.AddListener(() => ShowSubPage(resumePage, continueGame, resume));
            mainMenu.onClick.AddListener(() => ShowSubPage(mainMenuPage, mainMenuNo, mainMenu));
            quit.onClick.AddListener(() => ShowSubPage(quitPage, quitNo, quit));
            audioSettings.onClick.AddListener(OpenAudio);

            continueGame.onClick.AddListener(Close);
            checkpoint.onClick.AddListener(() => { Close(); Regroup?.Invoke(); });
            resumeBack.onClick.AddListener(BackToMain);

            audioBack.onClick.AddListener(BackToMain);
            bgm.onValueChanged.AddListener(value => GameSettings.BgmVolume = value);
            sfx.onValueChanged.AddListener(value => GameSettings.SfxVolume = value);
            bgmMinus.onClick.AddListener(() => bgm.value -= VolumeStep);
            bgmPlus.onClick.AddListener(() => bgm.value += VolumeStep);
            sfxMinus.onClick.AddListener(() => sfx.value -= VolumeStep);
            sfxPlus.onClick.AddListener(() => sfx.value += VolumeStep);

            mainMenuYes.onClick.AddListener(LeaveToMainMenu);
            mainMenuNo.onClick.AddListener(BackToMain);
            quitYes.onClick.AddListener(QuitGame);
            quitNo.onClick.AddListener(BackToMain);
        }

        void Update()
        {
            bool cancel = Pressed(Keyboard.current?.escapeKey) || GamepadPressed(pad => pad.startButton);
            bool confirm = Pressed(Keyboard.current?.enterKey) || GamepadPressed(pad => pad.buttonSouth);
            if (controlsCard.Intro)
            {
                if (cancel || confirm) controlsCard.Hide();
                if (cancel && (CanPause == null || CanPause())) Open();
            }
            else if (IsOpen && cancel)
            {
                if (mainPage.activeSelf) Close();
                else BackToMain();
            }
            else if (!IsOpen && cancel && (CanPause == null || CanPause())) Open();

            group.alpha = Mathf.MoveTowards(group.alpha, IsOpen ? 1 : 0, Time.unscaledDeltaTime * 8f);
            ScaleToward(gear.transform, gearHover.PointerOver && !IsOpen);
            foreach (var hover in hovers) if (hover.gameObject.activeInHierarchy) ScaleToward(hover.transform, hover.PointerOver);
        }

        void ScaleToward(Transform target, bool hovered)
        {
            float scale = Mathf.MoveTowards(target.localScale.x, hovered ? hoverScale : 1f, Time.unscaledDeltaTime);
            target.localScale = Vector3.one * scale;
        }

        public void Open()
        {
            IsOpen = true;
            resumeScale = Time.timeScale;
            Time.timeScale = 0;
            PauseController.SetPause(true);
            // Players keep their devices paired; only their gameplay actions go quiet while the menu has focus.
            silenced.Clear();
            foreach (var input in FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
                if (input.inputIsActive) { input.DeactivateInput(); silenced.Add(input); }
            EnsureEventSystem();
            group.blocksRaycasts = group.interactable = true;
            ShowPage(mainPage, resume);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            controlsCard.Hide();
            group.blocksRaycasts = group.interactable = false;
            foreach (var input in silenced) if (input != null) input.ActivateInput();
            silenced.Clear();
            Time.timeScale = resumeScale;
            PauseController.SetPause(false);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        void ShowPage(GameObject page, Selectable focus)
        {
            mainPage.SetActive(page == mainPage);
            resumePage.SetActive(page == resumePage);
            audioPage.SetActive(page == audioPage);
            mainMenuPage.SetActive(page == mainMenuPage);
            quitPage.SetActive(page == quitPage);
            Select(focus);
        }

        void ShowSubPage(GameObject page, Selectable focus, Selectable openedFrom)
        {
            returnFocus = openedFrom;
            ShowPage(page, focus);
        }

        void BackToMain() => ShowPage(mainPage, returnFocus != null ? returnFocus : resume);

        void OpenAudio()
        {
            bgm.SetValueWithoutNotify(GameSettings.BgmVolume);
            sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
            ShowSubPage(audioPage, bgm, audioSettings);
        }

        void LeaveToMainMenu()
        {
            Close();
            Time.timeScale = 1;
            string scene = config != null ? config.mainMenuScene : "MainMenu";
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
        }

        void QuitGame()
        {
            Close();
            Time.timeScale = 1;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void Select(Selectable target)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var obj = new GameObject("EventSystem (pause menu)", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EventSystem.current = obj.GetComponent<EventSystem>();
        }

        static bool Pressed(UnityEngine.InputSystem.Controls.ButtonControl key) => key != null && key.wasPressedThisFrame;
        static bool GamepadPressed(Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> button)
        {
            foreach (var pad in Gamepad.all) if (button(pad).wasPressedThisFrame) return true;
            return false;
        }
    }
}
