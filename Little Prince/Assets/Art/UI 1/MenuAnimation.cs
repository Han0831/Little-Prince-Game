using System;
using UnityEngine;

// Port of PlayCanvas menuAnimation.js: intro drop-in, planet spin, walker bob, cloud orbit.
public class MenuAnimation : MonoBehaviour
{
    [Tooltip("Positive turns counter-clockwise, so the ground moves left under the walkers")]
    [SerializeField] private float planetSpeed = 3f;
    [Tooltip("Degrees per second the cloud ring turns around the planet, same direction as the planet")]
    [SerializeField] private float cloudOrbitSpeed = 1.2f;
    [Tooltip("Clouds spread evenly around the planet; the cloud templates are repeated to reach this count")]
    [SerializeField] private int cloudCount = 12;
    [SerializeField] private float introDelay = 0.3f;
    [SerializeField] private float titleDrop = 0.9f;
    [SerializeField] private float startRise = 0.8f;

    [SerializeField] private RectTransform planet;
    [SerializeField] private RectTransform prince;
    [SerializeField] private RectTransform fox;
    [SerializeField] private RectTransform title;
    [SerializeField] private RectTransform startButton;
    [SerializeField] private RectTransform settingsButton;
    [SerializeField] private RectTransform[] clouds;

    public event Action IntroDone;
    public bool IsIntroDone { get; private set; }

    private class Cloud
    {
        public RectTransform rect;
        public float radius;
        public float angle;       // place on the ring, degrees counter-clockwise from the right
        public float designAngle; // angle the sprite was drawn for; its curve follows the ring there
        public float phase;
    }

    private float time;
    private float planetAngle;
    private float cloudAngle;
    private float idleStart;
    private Vector2 planetCenter;
    private Vector2 titleBase, startBase, settingsBase, princeBase, foxBase;
    private Cloud[] cloudStates;

    void Awake()
    {
        titleBase = title.anchoredPosition;
        startBase = startButton.anchoredPosition;
        settingsBase = settingsButton.anchoredPosition;
        princeBase = prince.anchoredPosition;
        foxBase = fox.anchoredPosition;

        // The cloud sprites are arcs drawn around the planet, so they orbit it as one ring.
        // Templates repeat at even spacing; one shared speed keeps the gaps even forever.
        planetCenter = planet.anchoredPosition;
        int count = clouds.Length == 0 ? 0 : Mathf.Max(cloudCount, clouds.Length);
        cloudStates = new Cloud[count];
        float startAngle = clouds.Length > 0 ? AngleOf(clouds[0]) : 0f;
        for (int i = 0; i < count; i++)
        {
            RectTransform template = clouds[i % clouds.Length];
            RectTransform rect = template;
            if (i >= clouds.Length)
            {
                rect = Instantiate(template, template.parent);
                rect.name = template.name + "_" + i;
            }
            cloudStates[i] = new Cloud
            {
                rect = rect,
                radius = (template.anchoredPosition - planetCenter).magnitude,
                angle = startAngle + i * 360f / count,
                designAngle = AngleOf(template),
                phase = i * 1.7f
            };
        }

        // Intro start state: title above the screen, START below, gear off to the right
        ApplyIntro(0f);
    }

    private float AngleOf(RectTransform rect)
    {
        Vector2 d = rect.anchoredPosition - planetCenter;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

    // ---- Easing ----

    private static float EaseOutBounce(float t)
    {
        const float n = 7.5625f, d = 2.75f;
        if (t < 1f / d) return n * t * t;
        if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
        if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
        t -= 2.625f / d;
        return n * t * t + 0.984375f;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private static float Progress(float t, float start, float duration)
    {
        return Mathf.Clamp01((t - start) / duration);
    }

    // ---- Intro ----

    private bool ApplyIntro(float t)
    {
        float d = introDelay;

        float kTitle = Progress(t, d, titleDrop);
        float titleY = Mathf.LerpUnclamped(titleBase.y + 750f, titleBase.y, EaseOutBounce(kTitle));
        title.anchoredPosition = new Vector2(titleBase.x, titleY);

        float startAt = d + titleDrop * 0.5f;
        float kStart = Progress(t, startAt, startRise);
        float startY = Mathf.LerpUnclamped(startBase.y - 700f, startBase.y, EaseOutBack(kStart));
        startButton.anchoredPosition = new Vector2(startBase.x, startY);

        float settingsAt = startAt + startRise * 0.6f;
        float kSettings = Progress(t, settingsAt, 0.6f);
        float settingsX = Mathf.LerpUnclamped(settingsBase.x + 400f, settingsBase.x, EaseOutBack(kSettings));
        settingsButton.anchoredPosition = new Vector2(settingsX, settingsBase.y);

        return kTitle >= 1f && kStart >= 1f && kSettings >= 1f;
    }

    private void FinishIntro()
    {
        IsIntroDone = true;
        idleStart = time;
        IntroDone?.Invoke();
    }

    // ---- Update ----

    void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        float t = time;

        // Planet turns slowly; the prince and fox stay on top, so they appear to walk across it
        planetAngle = (planetAngle + planetSpeed * dt) % 360f;
        planet.localEulerAngles = new Vector3(0f, 0f, planetAngle);

        // Walk cycle: a step bounce plus a slight sway
        float princeStep = t * Mathf.PI * 1.6f;
        prince.anchoredPosition = new Vector2(princeBase.x, princeBase.y + Mathf.Abs(Mathf.Sin(princeStep)) * 7f);
        prince.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(princeStep) * 1.5f);

        float foxStep = t * Mathf.PI * 2.4f + 0.8f;
        fox.anchoredPosition = new Vector2(foxBase.x, foxBase.y + Mathf.Abs(Mathf.Sin(foxStep)) * 5f);
        fox.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(foxStep) * 2f);

        // Cloud ring turns slower than the ground, with a little drift and bob per cloud
        cloudAngle = (cloudAngle + cloudOrbitSpeed * dt) % 360f;
        foreach (Cloud c in cloudStates)
        {
            float a = c.angle + cloudAngle + Mathf.Sin(t * 0.3f + c.phase) * 1.2f;
            float r = c.radius + Mathf.Sin(t * 0.4f + c.phase) * 6f;
            float rad = a * Mathf.Deg2Rad;
            c.rect.anchoredPosition = planetCenter + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * r;
            c.rect.localEulerAngles = new Vector3(0f, 0f, a - c.designAngle);
        }

        // Intro, then a gentle idle float on the title
        if (!IsIntroDone)
        {
            if (ApplyIntro(t)) FinishIntro();
        }
        else
        {
            float idle = t - idleStart;
            title.anchoredPosition = new Vector2(titleBase.x, titleBase.y + Mathf.Sin(idle * 1.6f) * 6f);
        }
    }
}
