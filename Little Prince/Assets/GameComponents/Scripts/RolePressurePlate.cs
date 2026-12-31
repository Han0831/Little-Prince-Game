using System.Collections.Generic;
using UnityEngine;

namespace LittlePrince.Level01
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RolePressurePlate : MechanismSignal
    {
        public CharacterRole role;
        public Transform tread;
        // When set, an occupant must be standing on this surface (feet on its top, centre within its width).
        public Collider2D standSurface;
        public SpriteRenderer indicator;
        public float depression = 0.14f;
        public Color inactiveColor = new Color(0.37f, 0.46f, 0.6f);
        public Color activeColor = new Color(1f, 0.89f, 0.43f);
        readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();
        Vector3 rest;
        public override bool Active => occupants.Count > 0;
        void Awake() { if (tread != null) rest = tread.localPosition; }
        void OnDisable() { occupants.Clear(); }
        void OnTriggerEnter2D(Collider2D other) { Register(other); }
        void OnTriggerStay2D(Collider2D other) { Register(other); }
        void Register(Collider2D other)
        {
            var actor = other.GetComponentInParent<PlayerController>();
            if (IsRole(actor, role) && !other.isTrigger && Standing(other)) occupants.Add(other);
            else occupants.Remove(other);
        }
        bool Standing(Collider2D other)
        {
            if (standSurface == null) return true;
            Bounds surface = standSurface.bounds, body = other.bounds;
            return body.min.y >= surface.max.y - .12f && body.min.y <= surface.max.y + .2f &&
                body.center.x >= surface.min.x && body.center.x <= surface.max.x;
        }
        void OnTriggerExit2D(Collider2D other) { occupants.Remove(other); }
        void Update()
        {
            occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
            if (tread != null) tread.localPosition = Vector3.MoveTowards(tread.localPosition,
                rest + (Active ? Vector3.down * depression : Vector3.zero), Time.deltaTime * 1.5f);
            if (indicator != null) indicator.color = Active ? activeColor : inactiveColor*Mathf.Lerp(.7f,1f,(Mathf.Sin(Time.time*3f)+1)*.5f);
        }
    }
}
