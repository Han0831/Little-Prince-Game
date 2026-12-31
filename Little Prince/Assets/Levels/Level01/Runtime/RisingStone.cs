using UnityEngine;

namespace LittlePrince.Level01
{
    // A stepping stone in the gap before the rose's planet: it waits below the ledge and rises into place
    // once the planet has come down from the sky, so the last stretch reads as the planet reaching out.
    public class RisingStone : MonoBehaviour
    {
        [Tooltip("How far below its resting place the stone waits.")]
        public float depth = 6f;
        [Tooltip("Planet landing progress (0-1) at which this stone starts rising, and how much landing the rise takes.")]
        public float startAt = .55f, span = .35f;

        PlanetApproach planet;
        Vector3 rest;
        float shown;

        void Awake() { rest = transform.localPosition; }
        void Start() { planet = FindFirstObjectByType<PlanetApproach>(); Place(); }
        void Update() { Place(); }

        void Place()
        {
            float target = planet == null ? 1 : Mathf.Clamp01((planet.Landing - startAt) / span);
            shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 1.5f);
            float eased = 1 - (1 - shown) * (1 - shown) * (1 - shown);
            transform.localPosition = rest + Vector3.down * depth * (1 - eased);
        }
    }
}
