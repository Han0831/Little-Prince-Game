using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // One floating key bubble ("[E] Pull lever") that follows a mechanism on screen.
    public class HUDPrompt : MonoBehaviour
    {
        public CanvasGroup group;
        public Image frame, tail;
        public TextMeshProUGUI keyLabel, verbLabel;
        public bool Wanted { get; set; }
        float bob;

        public void Set(string key, string verb, Color accent)
        {
            if (keyLabel.text != key) keyLabel.text = key;
            if (verbLabel.text != verb) verbLabel.text = verb;
            frame.color = tail.color = accent;
        }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, Wanted ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            bob += Time.unscaledDeltaTime;
            transform.GetChild(0).localPosition = Vector3.up * Mathf.Round(Mathf.Sin(bob * 3f) * 2f);
        }
    }
}
