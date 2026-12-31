using UnityEngine;
using UnityEngine.InputSystem;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Hold E/J at the windmill; the traveller reaching the far side secures the bridge.
    public class DesertWindBridge : MonoBehaviour
    {
        public GameObject bridge;
        public Transform sails;
        public Transform mill;
        public float millX, farX;
        public DesertSandstorm storm;
        Collider2D[] bridgeColliders;
        void Awake()
        {
            // With a sandstorm the bridge stays in place; the storm decides when it can be walked on.
            if (storm == null || bridge == null) return;
            bridge.SetActive(true);
            bridgeColliders = bridge.GetComponentsInChildren<Collider2D>(true);
            foreach (var c in bridgeColliders) c.enabled = false;
        }
        public bool Latched { get; private set; }
        public bool Held { get; private set; }
        void Update()
        {
            var s = FindFirstObjectByType<Level01Session>();
            if (s == null || s.Prince == null || s.Fox == null) return;
            bool Holding(PlayerController actor)
            {
                var input = actor.GetComponent<PlayerInput>();
                var action = input == null ? null : input.actions.FindAction("Interact");
                return Mathf.Abs(actor.transform.position.x - (transform.position.x + millX)) < 2.8f && action != null && action.IsPressed();
            }
            Held = Holding(s.Prince) || Holding(s.Fox);
            if (Held && (s.Prince.transform.position.x > transform.position.x + farX || s.Fox.transform.position.x > transform.position.x + farX)) Latched = true;
            if (storm != null)
            {
                storm.Open = Held || Latched;
                foreach (var c in bridgeColliders) c.enabled = storm.Cleared;
            }
            else if (bridge != null) bridge.SetActive(Held || Latched);
            if (sails != null && Held) sails.Rotate(0, 0, -90f * Time.deltaTime);
            if (mill != null) mill.localRotation = Quaternion.Euler(0, 0, Held ? Mathf.Sin(Time.time * 5f) * 1.5f : 0);
        }
    }
}
