using System;
using UnityEngine;

namespace LittlePrince.UI
{
    // Per-level HUD data: the shared LevelHUD prefab reads every string and traveller detail from here.
    [CreateAssetMenu(menuName = "Little Prince/Level UI Config")]
    public class LevelUIConfig : ScriptableObject
    {
        [Serializable]
        public class Control
        {
            public string action;   // Input action name in MultiPlayerInput.
            public string label;    // Short English verb shown after the key.
        }

        [Serializable]
        public class Traveller
        {
            public string displayName;
            public Sprite portrait;
            public Color accent = Color.white;
            public Control[] controls;
        }

        public string levelTitle;
        public string chapterNumber, chapterName;   // title card at level start, e.g. "Chapter I" / "The Rose Planet"
        public Traveller prince, fox;
        [TextArea(2, 4)] public string[] sectionHints;
        public string waiting = "Waiting for both travellers...";
        public string welcome = "Travel together. Footprints mark the Prince's plates, paws mark the Fox's.";
        public string checkpointSaved = "Checkpoint saved";
        public string returned = "Back at the checkpoint. This section has been restored.";
        public string regroup = "Backspace: regroup";
        public string ending = "The rose was waiting for them.";
        [TextArea(2, 4)] public string credits;
        [Header("Controls card and pause menu")]
        public string[] sharedNotes = { "Backspace: regroup at the last checkpoint", "Esc: pause" };
        public string introFooter = "Start walking when you're both ready  \u00B7  Enter to close";
        public string mainMenuScene = "MainMenu";
    }
}
