using UnityEngine;

namespace LittlePrince.Level02
{
    // The sundials release the entrance; the stationary pyramid stones provide the occlusion.
    public class DesertPyramidEntrance : MonoBehaviour
    {
        public DesertSundial sundials;
        public BoxCollider2D threshold;

        void Awake() => UpdateThreshold();
        void FixedUpdate() => UpdateThreshold();

        void UpdateThreshold()
        {
            if (threshold != null) threshold.enabled = sundials == null || !sundials.Complete;
        }
    }
}
