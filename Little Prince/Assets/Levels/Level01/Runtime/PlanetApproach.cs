using UnityEngine;

namespace LittlePrince.Level01
{
    // The rose's planet starts as a small light in the sky and grows as the travellers advance together.
    // Near the end it leaves the sky and settles into the level, where its top is real, walkable ground.
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlanetApproach : MonoBehaviour
    {
        public Level01Session session;
        public Camera view;
        public PlanetBackdrop backdrop;
        [Tooltip("World centre and radius of the planet once it has landed in the level.")]
        public Vector2 landedCenter;
        public float landedRadius = 10f;
        [Tooltip("World radius of the planet body at scale 1 (sprite pixels / pixels per unit).")]
        public float spriteRadius = 10f;
        [Tooltip("Trailing traveller x where growth starts and where the sky phase is complete.")]
        public float startX = 6f, arriveX = 345f;
        [Tooltip("Leading traveller x range over which the planet moves from the sky into the level.")]
        public Vector2 landing = new Vector2(398f, 430f);
        [Tooltip("Where the planet sits in the sky, in viewport coordinates.")]
        public Vector2 skyViewport = new Vector2(.76f, .7f);
        [Tooltip("Highest viewport y the glass dome may reach, so the rose stays below the hint banner. The dome top is 1.32 radii above the centre.")]
        public float skyTop = .82f;
        [Tooltip("Planet radius as a fraction of the screen height: at the start, and at the end of the sky phase.")]
        public float startScreenRadius = .035f, skyScreenRadius = .24f;
        public Color distantTint = new Color(.62f, .62f, .72f, 1f);

        SpriteRenderer sprite;
        float progress, shownProgress, shownLanding;

        // Journey progress (0-1) of the slower traveller; it never goes back, so a retry keeps the planet close.
        public float Progress => progress;
        public float Landing => shownLanding;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (backdrop != null) backdrop.showPlanet = false;
        }

        void LateUpdate()
        {
            if (view == null || session == null) return;
            float landingTarget = shownLanding;
            if (session.Prince != null && session.Fox != null)
            {
                float prince = session.Prince.transform.position.x, fox = session.Fox.transform.position.x;
                progress = Mathf.Max(progress, Mathf.InverseLerp(startX, arriveX, Mathf.Min(prince, fox)));
                landingTarget = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(landing.x, landing.y, Mathf.Max(prince, fox)));
            }
            if (session.Ending || session.Meeting) landingTarget = 1;
            float blend = 1 - Mathf.Exp(-Time.deltaTime * 2.5f);
            shownProgress = Mathf.Lerp(shownProgress, progress, blend);
            // Ease toward the target, with a linear floor so landing always completes within about a second and a half.
            shownLanding = Mathf.MoveTowards(Mathf.Lerp(shownLanding, landingTarget, blend), landingTarget, Time.deltaTime * .7f);

            // Ease in: almost still during the first lessons, clearly closer by the rope bridge.
            float screenRadius = Mathf.Lerp(startScreenRadius, skyScreenRadius, shownProgress * shownProgress);
            float skyRadius = screenRadius * 2f * view.orthographicSize;
            // As the planet grows it sinks, so the rose on top always stays in view.
            float skyY = Mathf.Min(skyViewport.y, skyTop - 1.32f * screenRadius);
            Vector2 skyCenter = view.ViewportToWorldPoint(new Vector3(skyViewport.x, skyY, 0));
            // Grow geometrically so the last stretch reads as approach rather than inflation.
            float radius = skyRadius * Mathf.Pow(landedRadius / skyRadius, shownLanding);
            Vector2 center = Vector2.Lerp(skyCenter, landedCenter, shownLanding);
            if (shownLanding < 1)
            {
                // Keep the sky planet on the screen pixel grid so it doesn't shimmer as the camera drifts.
                float unit = 2f * view.orthographicSize / Mathf.Max(1, Screen.height);
                Vector2 eye = view.transform.position;
                center = eye + new Vector2(Mathf.Round((center.x - eye.x) / unit), Mathf.Round((center.y - eye.y) / unit)) * unit;
            }
            transform.position = new Vector3(center.x, center.y, transform.position.z);
            transform.localScale = Vector3.one * (radius / spriteRadius);
            sprite.color = Color.Lerp(distantTint, Color.white, Mathf.Max(shownLanding, shownProgress * .5f));
        }
    }
}
