using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittlePrince.Level01
{
    // Once both travellers stand beside the rose, a short shared conversation plays before the chapter ends.
    // Either traveller's Interact key reveals or advances the current line.
    public class RoseEncounter : MonoBehaviour, IInteractable, ICharacterInteractable
    {
        public enum Speaker { Rose, Prince, Fox }
        [Serializable] public struct Line { public Speaker speaker; [TextArea(2, 3)] public string text; }

        public Level01Session session;
        public Line[] lines;
        public TMP_FontAsset font;
        public Sprite panel;
        public Color roseAccent = new Color(.92f, .38f, .42f);
        public Color textColor = new Color(.227f, .165f, .133f);
        public float charactersPerSecond = 40f;
        public string footer = "Interact: continue";

        public bool Active { get; private set; }
        public bool Finished { get; private set; }
        public int LineIndex => index;

        int index, lastAdvanceFrame = -1;
        float revealed;
        CanvasGroup group;
        TextMeshProUGUI speakerLabel, lineLabel;

        public void Begin()
        {
            if (Active || Finished || lines == null || lines.Length == 0) return;
            Active = true;
            session.Prince.SetExternallyLocked(true);
            session.Fox.SetExternallyLocked(true);
            session.hud.SetHint(""); // the section hint shares the top of the screen with the conversation
            if (group == null) BuildPanel();
            Show(0);
        }

        // Testing hook: behaves like one Interact press from either traveller.
        public void Advance()
        {
            if (!Active || Time.frameCount == lastAdvanceFrame) return;
            lastAdvanceFrame = Time.frameCount; // both travellers pressing together only counts once
            if (lineLabel.maxVisibleCharacters < lines[index].text.Length) { revealed = lines[index].text.Length; return; }
            if (index + 1 < lines.Length) { Show(index + 1); return; }
            Active = false;
            Finished = true;
            session.FinishMeeting();
        }

        public bool CanInteract(PlayerController actor) => Active;
        public void Interact(PlayerController actor) => Advance();
        public bool CanInteract() => Active;
        public void Interact() => Advance();

        void Show(int line)
        {
            index = line;
            revealed = 0;
            var current = lines[line];
            speakerLabel.text = current.speaker.ToString();
            speakerLabel.color = current.speaker == Speaker.Rose ? roseAccent
                : current.speaker == Speaker.Prince ? session.ui.prince.accent : session.ui.fox.accent;
            lineLabel.text = current.text;
            lineLabel.maxVisibleCharacters = 0;
        }

        void Update()
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, Active ? 1 : 0, Time.unscaledDeltaTime * 4f);
            if (!Active) return;
            revealed += Time.deltaTime * charactersPerSecond;
            lineLabel.maxVisibleCharacters = Mathf.Min(lines[index].text.Length, Mathf.FloorToInt(revealed));
        }

        void BuildPanel()
        {
            var root = new GameObject("Rose dialogue", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(session.hud.transform, false);
            // Top of the screen: the travellers stand low in the frame, under an empty sky.
            root.anchorMin = root.anchorMax = new Vector2(.5f, 1);
            root.pivot = new Vector2(.5f, 1);
            root.anchoredPosition = new Vector2(0, -36);
            root.sizeDelta = new Vector2(660, 150);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            var background = root.gameObject.AddComponent<Image>();
            background.sprite = panel;
            background.type = panel != null && panel.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            background.raycastTarget = false;
            speakerLabel = Label("Speaker", root, new Vector2(28, -16), 26, FontStyles.Bold);
            lineLabel = Label("Line", root, new Vector2(28, -50), 24, FontStyles.Normal);
            lineLabel.rectTransform.sizeDelta = new Vector2(-56, 80);
            var hint = Label("Continue", root, new Vector2(-24, 12), 16, FontStyles.Normal);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(1, 0);
            hint.rectTransform.sizeDelta = new Vector2(300, 24);
            hint.alignment = TextAlignmentOptions.BottomRight;
            hint.text = footer;
            hint.color = new Color(textColor.r, textColor.g, textColor.b, .55f);
        }

        TextMeshProUGUI Label(string name, RectTransform parent, Vector2 position, float size, FontStyles style)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(-56, 34);
            if (font != null) label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = textColor;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }
    }
}
