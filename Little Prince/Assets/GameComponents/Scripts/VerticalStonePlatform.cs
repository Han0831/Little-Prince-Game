using System.Collections.Generic;
using UnityEngine;

namespace LittlePrince.Level01
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class VerticalStonePlatform : MonoBehaviour
    {
        public MechanismSignal[] sources;
        public SignalRule rule = SignalRule.Any;
        public float travelHeight = 16f;
        public float lowerY = 0.9f;
        public bool useInitialAsLower = true;
        public float speed = 0.55f;
        public SpriteRenderer indicator;
        Rigidbody2D body;
        Vector2 lower;
        readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();
        public bool Powered => MechanismSignal.Read(sources, rule);
        public Vector2 LowerPosition => lower;
        void Awake() { body = GetComponent<Rigidbody2D>(); lower = useInitialAsLower ? body.position : new Vector2(body.position.x, lowerY); }
        void OnCollisionEnter2D(Collision2D hit) { TrackRider(hit); }
        void OnCollisionStay2D(Collision2D hit) { TrackRider(hit); }
        void TrackRider(Collision2D hit)
        {
            var rider = hit.rigidbody;
            if (rider != null && rider.GetComponent<PlayerController>() != null &&
                rider.worldCenterOfMass.y > body.position.y + 0.15f) riders.Add(rider);
        }
        void OnCollisionExit2D(Collision2D hit) { if (hit.rigidbody != null) riders.Remove(hit.rigidbody); }
        void FixedUpdate()
        {
            Vector2 next = Vector2.MoveTowards(body.position, lower + (Powered ? Vector2.up * travelHeight : Vector2.zero), speed * Time.fixedDeltaTime);
            Vector2 delta = next - body.position;
            var bounds = GetComponent<Collider2D>().bounds;
            riders.RemoveWhere(r => r == null || !r.gameObject.activeInHierarchy ||
                r.linearVelocity.y > 1f || r.worldCenterOfMass.x < bounds.min.x ||
                r.worldCenterOfMass.x > bounds.max.x || r.worldCenterOfMass.y > bounds.max.y + 2.5f);
            // Preserve each controller's velocity; transfer the platform's displacement exactly once.
            foreach (var rider in riders) rider.position += delta;
            body.MovePosition(next);
            if (indicator != null) indicator.color = Powered ? new Color(1, 0.89f, 0.43f) : new Color(0.37f, 0.46f, 0.6f);
        }
    }
}
