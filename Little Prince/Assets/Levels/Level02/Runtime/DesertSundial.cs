using UnityEngine;
using UnityEngine.InputSystem;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Each traveller holds their own sun dial. Once charged the gate stays open.
    public class DesertSundial : MechanismSignal
    {
        public float princeX, foxX, chargeSeconds = 1.5f;
        public SpriteRenderer princeDial, foxDial;
        public LineRenderer progress;
        // Optional framed bar behind the fill; the fill is `progress`.
        public LineRenderer progressFrame, progressTrack;
        public float barHalfWidth = 2.5f;
        public float Charge { get; private set; }
        public bool PrinceHolding { get; private set; }
        public bool FoxHolding { get; private set; }
        public bool Complete => complete;
        bool complete;
        float completedAt = -1, shown;
        public override bool Active => complete;
        public bool Near(PlayerController actor, float x) => actor != null &&
            Mathf.Abs(actor.transform.position.x - (transform.position.x + x)) < 2f && Mathf.Abs(actor.transform.position.y - DialBase(x)) < 3f;
        // A dial may stand on raised ground; measure from its own base, not the segment's.
        public float DialBase(float x)
        {
            var dial = x == princeX ? princeDial : x == foxX ? foxDial : null;
            return dial != null ? dial.transform.position.y : transform.position.y;
        }
        void Update()
        {
            var s = FindFirstObjectByType<Level01Session>();
            if (s == null || s.Prince == null || s.Fox == null) return;
            bool Holding(PlayerController actor, float x)
            {
                var input = actor.GetComponent<PlayerInput>();
                var action = input == null ? null : input.actions.FindAction("Interact");
                return Near(actor, x) && action != null && action.IsPressed();
            }
            bool a = Holding(s.Prince, princeX), b = Holding(s.Fox, foxX);
            PrinceHolding = a; FoxHolding = b;
            if (!complete)
            {
                Charge = a && b ? Mathf.Min(chargeSeconds, Charge + Time.deltaTime) : Mathf.Max(0, Charge - Time.deltaTime * 2);
                if (Charge >= chargeSeconds) { complete = true; completedAt = Time.time; }
            }
            if (princeDial != null) princeDial.color = complete || a ? Color.white : new Color(.72f,.72f,.72f,1);
            if (foxDial != null) foxDial.color = complete || b ? Color.white : new Color(.72f,.72f,.72f,1);
            if (progress == null) return;
            if (progressFrame == null) { LegacyLine(); return; }
            // The bar appears once someone stands at a dial, stays while charging and lingers briefly when done.
            bool wanted = complete ? Time.time - completedAt < 1.6f : Charge > 0 || Near(s.Prince, princeX) || Near(s.Fox, foxX);
            shown = Mathf.MoveTowards(shown, wanted ? 1 : 0, Time.deltaTime * 4);
            float t = Mathf.Clamp01(Charge / chargeSeconds);
            Bar(progressFrame, 1, new Color(.36f, .2f, .1f), shown, .12f);
            Bar(progressTrack, 1, new Color(.55f, .36f, .2f), shown);
            Color gold = new Color(1f, .82f, .3f);
            float pulse = a && b && !complete ? .75f + .25f * Mathf.Sin(Time.time * 18f) : 1f;
            if (complete) gold = Color.Lerp(Color.white, gold, Mathf.Clamp01((Time.time - completedAt) * 2.5f));
            Bar(progress, t, gold * new Color(pulse, pulse, pulse, 1), shown);
            progress.enabled &= t > 0;
        }
        void Bar(LineRenderer line, float fill, Color colour, float alpha, float pad = 0)
        {
            line.enabled = alpha > 0;
            if (!line.enabled) return;
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(-barHalfWidth - pad, 0, 0));
            line.SetPosition(1, new Vector3(-barHalfWidth + 2 * barHalfWidth * fill + pad, 0, 0));
            colour.a = alpha;
            line.startColor = line.endColor = colour;
        }
        void LegacyLine()
        {
            progress.enabled = Charge > 0;
            progress.SetPosition(0, new Vector3(-2, 0, 0));
            progress.SetPosition(1, new Vector3(-2 + 4 * Mathf.Clamp01(Charge / chargeSeconds), 0, 0));
        }
    }
}
