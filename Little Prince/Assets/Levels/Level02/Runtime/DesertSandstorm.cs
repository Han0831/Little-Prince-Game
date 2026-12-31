using UnityEngine;

namespace LittlePrince.Level02
{
    // A sandstorm hides the cloth bridge. The windmill blows it away to the right and the bridge fades in;
    // only once the dust has mostly cleared can anyone walk on it.
    public class DesertSandstorm : MonoBehaviour
    {
        public SpriteRenderer[] layers;
        public SpriteRenderer[] bridgeArt;
        public float blowDistance = 14f;
        public float clearSpeed = .7f, returnSpeed = .45f;
        public bool Open { get; set; }
        public bool Cleared => clear > .7f;
        float clear;
        Vector3[] rest;
        float[] alpha;

        void Awake()
        {
            rest = new Vector3[layers.Length];
            alpha = new float[layers.Length];
            for (int i = 0; i < layers.Length; i++) { rest[i] = layers[i].transform.localPosition; alpha[i] = layers[i].color.a; }
        }

        void Update()
        {
            clear = Mathf.MoveTowards(clear, Open ? 1 : 0, Time.deltaTime * (Open ? clearSpeed : returnSpeed));
            float blown = clear * clear;
            for (int i = 0; i < layers.Length; i++)
            {
                // Each layer churns on its own phase; layers further back drift slower.
                float phase = Time.time * (.6f + i * .23f) + i * 1.7f;
                float swirl = Mathf.Sin(phase) * (.35f + i * .1f);
                float bob = Mathf.Cos(phase * .8f) * .18f;
                var offset = new Vector3(swirl + blown * blowDistance * (1 + i * .25f), bob + blown * (.8f + i * .3f), 0);
                // Move in whole pixels so the pixel art stays crisp.
                offset.x = Mathf.Round(offset.x * 16) / 16; offset.y = Mathf.Round(offset.y * 16) / 16;
                layers[i].transform.localPosition = rest[i] + offset;
                layers[i].flipX = i % 2 == 1;
                Fade(layers[i], alpha[i] * (1 - Mathf.SmoothStep(0, 1, clear * 1.15f)));
            }
            float shown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .9f, clear));
            foreach (var art in bridgeArt) if (art != null) Fade(art, shown);
        }

        static void Fade(SpriteRenderer renderer, float a)
        {
            var c = renderer.color; c.a = a; renderer.color = c;
        }
    }
}
