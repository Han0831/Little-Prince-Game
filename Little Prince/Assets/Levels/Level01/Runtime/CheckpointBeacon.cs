using UnityEngine;
namespace LittlePrince.Level01
{
    public class CheckpointBeacon : MonoBehaviour
    {
        public Level01Session session;
        public int number;
        public Transform flag;
        public float loweredDistance = .8f;
        public bool Saved => number <= session.Checkpoint;
        Vector3 raised;
        Vector3 lowered;
        void Awake()
        {
            raised = flag.localPosition;
            lowered = raised + Vector3.down * loweredDistance;
            flag.localPosition = Saved ? raised : lowered;
        }
        void Update()
        {
            var target = Saved ? raised : lowered;
            flag.localPosition = Vector3.MoveTowards(flag.localPosition, target, Time.deltaTime * .9f);
        }
    }
}
