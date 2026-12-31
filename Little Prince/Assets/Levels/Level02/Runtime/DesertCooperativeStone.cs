using UnityEngine;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Both travellers push the stone to the edge; it settles in the pit as a stepping stone.
    public class DesertCooperativeStone : MonoBehaviour
    {
        public Rigidbody2D stone;
        public float pitLeft = 27f;
        public float destinationX;
        public float settledBottomY = -1.9f;
        public float speed = 2.2f;
        public bool Complete { get; private set; }
        bool settling;
        void FixedUpdate()
        {
            if (Complete || stone == null) return;
            float target = transform.position.x + destinationX;
            if (settling)
            {
                var destination = new Vector2(target, transform.position.y + settledBottomY);
                var nextPosition = Vector2.MoveTowards(stone.position, destination, speed * 1.6f * Time.fixedDeltaTime);
                stone.MovePosition(nextPosition);
                if (Vector2.Distance(nextPosition, destination) < .01f) Complete = true;
                return;
            }
            var session = FindFirstObjectByType<Level01Session>();
            if (session == null || session.Prince == null || session.Fox == null) return;
            var a = session.Prince; var b = session.Fox;
            bool Pushes(PlayerController actor)
            {
                var p = actor.transform.position;
                return p.x < stone.position.x && p.x > stone.position.x - 6f && Mathf.Abs(p.y - stone.position.y) < 3.5f && actor.GetMoveInput().x > .5f;
            }
            if (!Pushes(a) || !Pushes(b)) return;
            var edge = transform.position.x + pitLeft;
            var next = Mathf.MoveTowards(stone.position.x, edge, speed * Time.fixedDeltaTime);
            stone.MovePosition(new Vector2(next, stone.position.y));
            if (next >= edge - .01f) settling = true;
        }
    }
}
