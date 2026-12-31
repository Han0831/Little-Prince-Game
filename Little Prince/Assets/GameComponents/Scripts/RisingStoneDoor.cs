using UnityEngine;

namespace LittlePrince.Level01
{
    public class RisingStoneDoor : MonoBehaviour
    {
        public MechanismSignal[] sources;
        public SignalRule rule;
        public Rigidbody2D slab;
        public float openHeight = 9f;
        public float speed = 3f;
        public float jumpBarrierTop = 6.8f;
        public bool jumpBarrierAlways;
        public SpriteRenderer indicator;
        // Fixed top of the arch. Created at runtime when not authored, so the arch top stays solid
        // whether the slab is closed, moving or retracted.
        public BoxCollider2D lintel;
        // Push-open mode: the leaves swing inward through these pre-drawn frames (closed first) instead of the slab rising.
        // The slab stays put and only its collider follows the leaves.
        public GameObject[] leafFrames;
        public float swingSeconds = .9f;
        Vector2 closed;
        BoxCollider2D slabCollider;
        BoxCollider2D jumpBarrier;
        float apertureTop, closedWidth;
        int shownFrame = -1;
        public bool Powered => MechanismSignal.Read(sources, rule);
        public bool Obstructed { get; private set; }
        public bool Swinging => leafFrames != null && leafFrames.Length > 0;
        // 0 = closed, 1 = fully open, in either mode.
        public float Progress { get; private set; }
        public bool Travelling { get; private set; }
        void Awake()
        {
            if (slab == null) return;
            closed = slab.position;
            slabCollider = slab.GetComponent<BoxCollider2D>();
            closedWidth = slabCollider.size.x;
            float colliderTop = slabCollider.offset.y + slabCollider.size.y * .5f;
            var aperture = GetComponent<DoorAperture>();
            // Only the part of the slab still visible inside the doorway may collide; the rest is hidden in the arch.
            apertureTop = aperture != null ? Mathf.Min(aperture.height, colliderTop) : colliderTop;
            if (lintel == null && colliderTop - apertureTop > .05f)
            {
                var top = new GameObject("Arch lintel collider");
                top.layer = slab.gameObject.layer;
                top.transform.SetParent(transform, false);
                top.transform.localPosition = slab.transform.localPosition;
                lintel = top.AddComponent<BoxCollider2D>();
                lintel.size = new Vector2(closedWidth + 1.3f, colliderTop - apertureTop);
                lintel.offset = new Vector2(slabCollider.offset.x, (apertureTop + colliderTop) * .5f);
            }
            // Extend the closed gate above its artwork so Fox cannot jump over it.
            float barrierTop = jumpBarrierTop;
            if (colliderTop < barrierTop)
            {
                var barrier = new GameObject("Closed gate jump barrier");
                barrier.layer = slab.gameObject.layer;
                barrier.transform.SetParent(transform, false);
                barrier.transform.localPosition = slab.transform.localPosition;
                jumpBarrier = barrier.AddComponent<BoxCollider2D>();
                jumpBarrier.size = new Vector2(closedWidth, barrierTop - colliderTop);
                jumpBarrier.offset = new Vector2(slabCollider.offset.x, (barrierTop + colliderTop) * .5f);
                jumpBarrier.enabled = jumpBarrierAlways || !Powered;
            }
            FitSlabCollider();
            ShowLeaves();
        }
        void ShowLeaves()
        {
            if (!Swinging) return;
            int frame = Mathf.Clamp(Mathf.RoundToInt(Progress * (leafFrames.Length - 1)), 0, leafFrames.Length - 1);
            if (frame == shownFrame) return;
            for (int i = 0; i < leafFrames.Length; i++) if (leafFrames[i] != null) leafFrames[i].SetActive(i == frame);
            shownFrame = frame;
        }
        void FitSlabCollider()
        {
            // Swinging leaves block the doorway until they are mostly open.
            if (Swinging) { slabCollider.enabled = Progress < .45f; return; }
            float visible = apertureTop - (slab.position.y - closed.y);
            slabCollider.enabled = visible > .05f;
            if (!slabCollider.enabled) return;
            slabCollider.size = new Vector2(closedWidth, visible);
            slabCollider.offset = new Vector2(slabCollider.offset.x, visible * .5f);
        }
        void FixedUpdate()
        {
            if (slab == null) return;
            if (jumpBarrier != null) jumpBarrier.enabled = jumpBarrierAlways || !Powered;
            Obstructed = false;
            if (!Powered)
            {
                Vector2 center = closed + (Vector2)slab.transform.TransformVector(new Vector2(slabCollider.offset.x, apertureTop * .5f));
                Vector2 size = (Vector2)slab.transform.TransformVector(new Vector2(closedWidth, apertureTop)) + new Vector2(0.35f, 0.2f);
                foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0))
                    if (!hit.isTrigger && hit.GetComponentInParent<PlayerController>() != null) Obstructed = true;
            }
            // Hold open while someone occupies the doorway; never crush a returning player.
            float target = Powered ? 1 : 0;
            if (Swinging)
            {
                if (Powered || !Obstructed) Progress = Mathf.MoveTowards(Progress, target, Time.fixedDeltaTime / Mathf.Max(.05f, swingSeconds));
                ShowLeaves();
            }
            else
            {
                if (Powered || !Obstructed) slab.MovePosition(Vector2.MoveTowards(slab.position,
                    closed + (Powered ? Vector2.up * openHeight : Vector2.zero), speed * Time.fixedDeltaTime));
                Progress = openHeight > 0 ? Mathf.Clamp01((slab.position.y - closed.y) / openHeight) : 0;
            }
            Travelling = !Obstructed && Mathf.Abs(Progress - target) > .004f;
            FitSlabCollider();
            if (indicator != null) indicator.color = Powered || Obstructed ? new Color(1, 0.89f, 0.43f) : new Color(0.37f, 0.46f, 0.6f);
        }
    }
}
