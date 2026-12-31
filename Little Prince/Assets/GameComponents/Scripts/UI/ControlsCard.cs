using System;
using LittlePrince.Level01;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // Full controls reference for both travellers. Shown once at level start (intro) and from the pause menu.
    public class ControlsCard : MonoBehaviour
    {
        [Serializable]
        public class Column
        {
            public Image portrait, tag;
            public TextMeshProUGUI name, controls;
        }

        public CanvasGroup group;
        public Column prince, fox;
        public TextMeshProUGUI subtitle, notes, footer;
        public Button back;
        public bool Visible { get; private set; }
        public bool Intro { get; private set; }
        public bool IntroOnScreen
        {
            get
            {
                if (!Visible || !Intro || Camera.main == null) return false;
                var p = Camera.main.WorldToViewportPoint(transform.position);
                return p.z > 0 && p.x > -.4f && p.x < 1.4f && p.y > -.25f && p.y < 1.25f;
            }
        }
        Transform screenParent;
        GameObject worldCanvas;

        public void Configure(LevelUIConfig config)
        {
            Fill(prince, config.prince);
            Fill(fox, config.fox);
            notes.text = string.Join("   \u00B7   ", config.sharedNotes ?? new string[0]);
        }

        public void Bind(CharacterRole role, LevelUIConfig.Traveller info, PlayerInput input)
        {
            (role == CharacterRole.Prince ? prince : fox).controls.text = CardText(info, input);
        }

        // The card's text is light on a dark stone, so keys are lettered in the traveller's colour instead of the
        // badge's translucent highlight (TMP draws <mark> over the glyphs, which washes light lettering out).
        static string CardText(LevelUIConfig.Traveller info, PlayerInput input)
        {
            string open = "<color=#" + ColorUtility.ToHtmlStringRGB(info.accent) + ">";
            var lines = new System.Collections.Generic.List<string>();
            foreach (var c in info.controls ?? new LevelUIConfig.Control[0])
                lines.Add(open + LevelHUD.KeyFor(input, c.action) + "</color>  " + c.label);
            return string.Join("\n", lines);
        }

        const float BodySize = 24, NoteSize = 22, CardWidth = 1040;

        public void Show(bool intro, string subtitleText, string footerText)
        {
            if (intro) PlaceInWorld();
            else ReturnToScreen();
            Visible = true;
            Intro = intro;
            subtitle.text = subtitleText;
            footer.text = footerText;
            footer.gameObject.SetActive(!string.IsNullOrEmpty(footerText));
            back.gameObject.SetActive(!intro);
            group.blocksRaycasts = group.interactable = !intro;
        }

        public void Hide()
        {
            Visible = Intro = false;
            group.blocksRaycasts = group.interactable = false;
        }

        void Awake()
        {
            screenParent = transform.parent;
            ApplyStoneStyle();
            group.alpha = 0;
            Hide();
        }

        // The opening sign belongs to the level, not to the camera or either traveller.
        // The same card returns to screen space when opened from the pause menu.
        void PlaceInWorld()
        {
            var camera = Camera.main;
            if (camera == null || !camera.orthographic) return;
            if (worldCanvas == null)
            {
                worldCanvas = new GameObject("Controls stone · world anchor", typeof(RectTransform), typeof(Canvas));
                var canvas = worldCanvas.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 12;
            }
            var worldRect = (RectTransform)worldCanvas.transform;
            worldRect.sizeDelta = new Vector2(1280, 720);
            float unitsPerPixel = camera.orthographicSize * 2f / 720f;
            worldRect.localScale = Vector3.one * unitsPerPixel;
            worldRect.position = camera.ViewportToWorldPoint(new Vector3(.5f, .73f, Mathf.Max(camera.nearClipPlane + .1f, 1f)));
            worldRect.rotation = camera.transform.rotation;
            var rect = (RectTransform)transform;
            rect.SetParent(worldRect, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(CardWidth, 0);
        }

        void ReturnToScreen()
        {
            var rect = (RectTransform)transform;
            if (rect.parent == screenParent) return;
            rect.SetParent(screenParent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -16);
            rect.sizeDelta = new Vector2(CardWidth, 0);
        }

        void OnDestroy() { if (worldCanvas != null) Destroy(worldCanvas); }

        void ApplyStoneStyle()
        {
            // Tint the existing pixel-sliced panel so its frame retains crisp pixel edges.
            var panel = GetComponent<Image>();
            // A darker stone than the HUD panels so the light lettering reads clearly over the night sky.
            if (panel != null) panel.color = new Color(.27f, .21f, .31f, .98f);
            StoneLine("Stone rim top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(15, -15), new Vector2(-15, -12));
            StoneLine("Stone rim bottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(15, 12), new Vector2(-15, 15));
            StoneLine("Stone rim left", new Vector2(0, 0), new Vector2(0, 1), new Vector2(12, 15), new Vector2(15, -15));
            StoneLine("Stone rim right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-15, 15), new Vector2(-12, -15));
            var light = new Color(1f, .95f, .82f);
            var muted = new Color(.91f, .85f, .80f);
            foreach (var text in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.color = light;
                if (text.fontSize < 30) text.fontSize = BodySize;
                // A one-pixel dark drop shadow keeps the pixel lettering crisp against the stone.
                var material = text.fontMaterial;
                material.EnableKeyword("UNDERLAY_ON");
                material.SetColor("_UnderlayColor", new Color(.08f, .05f, .07f, .85f));
                material.SetFloat("_UnderlayOffsetX", .35f);
                material.SetFloat("_UnderlayOffsetY", -.35f);
                material.SetFloat("_UnderlaySoftness", 0);
            }
            subtitle.color = footer.color = muted;
            subtitle.fontSize = footer.fontSize = notes.fontSize = NoteSize;
            prince.name.color = fox.name.color = new Color(.2f, .13f, .12f);
            prince.name.fontSize = fox.name.fontSize = 20; // must fit its name tag
            foreach (var column in new[] { prince, fox }) column.name.fontMaterial.DisableKeyword("UNDERLAY_ON");
            // Wider card and columns so the larger key lines fit on one row each.
            ((RectTransform)transform).sizeDelta = new Vector2(CardWidth, 0);
            var row = prince.controls.transform.parent.parent.GetComponent<LayoutElement>();
            if (row != null) { row.preferredWidth = CardWidth - 80; row.preferredHeight = 150; }
            foreach (var column in new[] { prince, fox })
            {
                var frame = column.portrait.transform.parent.GetComponent<Image>();
                if (frame != null) frame.color = new Color(.68f, .57f, .7f);
            }
        }

        void StoneLine(string label, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var line = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var rect = (RectTransform)line.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            line.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = line.GetComponent<Image>();
            image.color = new Color(.68f, .55f, .52f, .85f);
            image.raycastTarget = false;
            rect.SetAsFirstSibling();
        }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, Visible ? 1 : 0, Time.unscaledDeltaTime * 5f);
        }

        static void Fill(Column column, LevelUIConfig.Traveller info)
        {
            column.name.text = info.displayName;
            column.tag.color = info.accent;
            column.portrait.sprite = info.portrait;
            column.portrait.enabled = info.portrait != null;
        }
    }
}
