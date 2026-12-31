using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // Corner card for one traveller: portrait, name and that player's own key bindings.
    public class PlayerBadge : MonoBehaviour
    {
        public CanvasGroup group;
        public Image portrait, accent;
        public TextMeshProUGUI nameLabel, controlsLabel;
        public float awakeSeconds = 10f, restingAlpha = .6f;
        public bool Shown { get; set; } = true;   // the HUD hides badges while the travellers are on the move
        float awakeUntil;

        public void Waiting(LevelUIConfig.Traveller info, string text)
        {
            Show(info);
            controlsLabel.text = text;
            awakeUntil = float.MaxValue;
        }

        public void Bind(LevelUIConfig.Traveller info, PlayerInput input)
        {
            Show(info);
            controlsLabel.text = ControlsText(info, input);
            Wake();
        }

        // One line per control. Keys sit on a highlight in the traveller's colour; the text itself stays dark.
        public static string ControlsText(LevelUIConfig.Traveller info, PlayerInput input)
        {
            string mark = "<mark=#" + ColorUtility.ToHtmlStringRGB(info.accent) + "AA> ";
            return string.Join("\n", (info.controls ?? new LevelUIConfig.Control[0])
                .Select(c => mark + LevelHUD.KeyFor(input, c.action) + " </mark> " + c.label));
        }

        public void Wake() { awakeUntil = Time.time + awakeSeconds; }

        void Show(LevelUIConfig.Traveller info)
        {
            nameLabel.text = info.displayName;
            accent.color = info.accent;
            portrait.sprite = info.portrait;
            portrait.enabled = info.portrait != null;
        }

        void Update()
        {
            float target = !Shown ? 0f : Time.time < awakeUntil ? 1f : restingAlpha;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 1.5f);
        }
    }
}
