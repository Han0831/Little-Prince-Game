using UnityEngine;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // A missed crossing returns both travellers to their last shared checkpoint.
    public class DesertQuicksand : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var session = FindFirstObjectByType<Level01Session>();
            if (session != null && !session.Resetting) session.ReturnToCheckpoint();
        }
    }
}
