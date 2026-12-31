using UnityEngine;

namespace LittlePrince.UI
{
    // Same PlayerPrefs keys and behaviour as the main menu's settings panel, so both menus stay in sync.
    public static class GameSettings
    {
        public const string VolumeKey = "littlePrince.volume";
        public const string QualityKey = "littlePrince.quality";
        public const string BgmKey = "littlePrince.bgm";
        public const string SfxKey = "littlePrince.sfx";

        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            set { AudioListener.volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); }
        }

        // In-level music and sound effects; both are scaled by Volume, the main menu's master slider.
        public static float BgmVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, 1f));
            set => PlayerPrefs.SetFloat(BgmKey, Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            set => PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        }

        public static bool HighQuality
        {
            get => PlayerPrefs.GetString(QualityKey, "high") != "low";
            set { QualityRenderScale.Apply(value ? 1f : 0.75f); PlayerPrefs.SetString(QualityKey, value ? "high" : "low"); PlayerPrefs.Save(); }
        }

        public static void ToggleFullscreen()
        {
            if (Screen.fullScreen) Screen.fullScreenMode = FullScreenMode.Windowed;
            else
            {
                Resolution native = Screen.currentResolution;
                Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            }
        }
    }
}
