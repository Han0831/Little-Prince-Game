using UnityEngine;

namespace LittlePrince.Level01
{
    public class RotatingStoneRamp : MonoBehaviour
    {
        public MechanismSignal[] sources;
        public SignalRule rule;
        public PullRope completedRope;
        public Rigidbody2D slab;
        public float offAngle = -40f;
        public float onAngle = 17f;
        public float degreesPerSecond = 18f;
        public SpriteRenderer indicator;
        public bool Powered => MechanismSignal.Read(sources, rule) || (completedRope != null && completedRope.Broken);
        void FixedUpdate()
        {
            if (slab != null) slab.MoveRotation(Mathf.MoveTowardsAngle(slab.rotation,
                Powered ? onAngle : offAngle, degreesPerSecond * Time.fixedDeltaTime));
            if (indicator != null) indicator.color = Powered ? new Color(1, 0.89f, 0.43f) : new Color(0.37f, 0.46f, 0.6f);
        }
    }
}
