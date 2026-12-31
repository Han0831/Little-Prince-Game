using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LittlePrince.Level01
{
    // A short, self-contained interlude between the rose and the next planet.
    // The HUD has already faded to black; leaving it black beneath this canvas
    // makes both ends of the journey seamless with the existing scene change.
    public static class StarJourney
    {
        const float FadeIn = 1f, Hold = 2.5f, FadeOut = 1f;
        const int StarCount = 45;

        struct Star
        {
            public RectTransform rect;
            public CanvasGroup group;
            public float x, y, speed, phase, brightness;
        }

        public static IEnumerator Play()
        {
            var root = new GameObject("Star journey", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            group.interactable = false;

            var sky = Rectangle("Night sky", root.transform, new Color(.035f, .065f, .12f, 1));
            sky.anchorMin = Vector2.zero;
            sky.anchorMax = Vector2.one;
            sky.offsetMin = sky.offsetMax = Vector2.zero;

            var rng = new System.Random(1263);
            var stars = new Star[StarCount];
            for (int i = 0; i < stars.Length; i++)
            {
                var star = new GameObject("Star " + (i + 1), typeof(RectTransform), typeof(CanvasGroup));
                star.transform.SetParent(root.transform, false);
                var rect = star.GetComponent<RectTransform>();
                float size = i < 5 ? 5f : i < 16 ? 3f : 2f;
                rect.sizeDelta = new Vector2(size, size);
                var horizontal = Rectangle("Light", rect, new Color(1f, .89f, .69f, 1));
                horizontal.anchorMin = horizontal.anchorMax = new Vector2(.5f, .5f);
                horizontal.sizeDelta = i < 5 ? new Vector2(size * 2.2f, 2f) : new Vector2(size, size);
                if (i < 5)
                {
                    var vertical = Rectangle("Ray", rect, new Color(1f, .89f, .69f, 1));
                    vertical.anchorMin = vertical.anchorMax = new Vector2(.5f, .5f);
                    vertical.sizeDelta = new Vector2(2f, size * 2.2f);
                }
                stars[i] = new Star {
                    rect = rect, group = star.GetComponent<CanvasGroup>(),
                    x = (float)rng.NextDouble(), y = .06f + .88f * (float)rng.NextDouble(),
                    speed = .012f + .012f * (float)rng.NextDouble(),
                    phase = (float)rng.NextDouble() * Mathf.PI * 2,
                    brightness = .35f + .38f * (float)rng.NextDouble()
                };
            }

            float duration = FadeIn + Hold + FadeOut;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Min(Mathf.Clamp01(elapsed / FadeIn),
                    Mathf.Clamp01((duration - elapsed) / FadeOut));
                foreach (var star in stars)
                {
                    var position = new Vector2(Mathf.Repeat(star.x - elapsed * star.speed, 1), star.y);
                    star.rect.anchorMin = star.rect.anchorMax = position;
                    star.rect.anchoredPosition = Vector2.zero;
                    star.group.alpha = star.brightness * (.8f + .2f * Mathf.Sin(elapsed * 1.1f + star.phase));
                }
                yield return null;
            }
            group.alpha = 0;
            UnityEngine.Object.Destroy(root);
        }

        static RectTransform Rectangle(string name, Transform parent, Color color)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            var image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return item.GetComponent<RectTransform>();
        }
    }
}
