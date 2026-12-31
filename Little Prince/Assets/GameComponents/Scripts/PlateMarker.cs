using UnityEngine;

namespace LittlePrince.Level01
{
    // Floating badge that says whose plate this is from across the room.
    // The badge bobs while the plate waits and sinks back once its traveller stands on it.
    public class PlateMarker : MonoBehaviour
    {
        public RolePressurePlate plate;
        public Transform badge;
        public SpriteRenderer frame, portrait, halo;
        public float bob = .08f, pixelsPerUnit = 16f;
        Vector3 rest;
        float shown = 1, glow = .2f;

        void Awake() { rest = badge.localPosition; }

        void Update()
        {
            bool pressed = plate != null && plate.Active;
            shown = Mathf.MoveTowards(shown, pressed ? .3f : 1f, Time.deltaTime * 3f);
            // Bob in whole badge pixels so the pixel art never shimmers between texels.
            float offset = pressed ? -.15f : Mathf.Round(Mathf.Sin(Time.time * 2.4f) * bob * pixelsPerUnit) / pixelsPerUnit;
            badge.localPosition = rest + Vector3.up * offset;
            glow = Mathf.MoveTowards(glow, pressed ? .85f : .45f + Mathf.Sin(Time.time * 3f) * .12f, Time.deltaTime * 2f);
            Fade(frame, shown);
            Fade(portrait, shown);
            Fade(halo, glow);
        }

        static void Fade(SpriteRenderer renderer, float alpha)
        {
            if (renderer == null) return;   // halo is optional; plates no longer have one
            var colour = renderer.color;
            colour.a = alpha;
            renderer.color = colour;
        }
    }
}
