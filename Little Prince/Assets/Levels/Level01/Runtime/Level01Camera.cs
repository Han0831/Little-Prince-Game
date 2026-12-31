using UnityEngine;
namespace LittlePrince.Level01
{
    [RequireComponent(typeof(Camera))]
    public class Level01Camera : MonoBehaviour
    {
        public Level01Session session;
        public float minimumSize = 6.5f;
        public float maximumSize = 15f;
        Camera view;
        Vector3 velocity;
        float sizeVelocity, princeFloor, foxFloor, splitHold;
        void Awake() { view = GetComponent<Camera>(); }
        void LateUpdate()
        {
            if (session.Prince == null || session.Fox == null) return;
            var a=session.Prince.GetComponent<Collider2D>().bounds;
            var b=session.Fox.GetComponent<Collider2D>().bounds;
            SampleFloor(session.Prince,ref princeFloor);SampleFloor(session.Fox,ref foxFloor);
            if(Mathf.Abs(princeFloor-foxFloor)>1.8f || (Mathf.Abs(princeFloor-foxFloor)>.5f && Mathf.Abs(a.center.y-b.center.y)>3.5f))splitHold=.5f;
            else splitHold=Mathf.Max(0,splitHold-Time.deltaTime);
            var bounds=a;bounds.Encapsulate(b);
            // Fit the actors with readable margins, instead of adding five units on both sides.
            float size=Mathf.Clamp(Mathf.Max(minimumSize,(bounds.extents.x+1.8f)/view.aspect,bounds.extents.y+1.6f),minimumSize,maximumSize);
            view.orthographicSize=Mathf.SmoothDamp(view.orthographicSize,size,ref sizeVelocity,size>view.orthographicSize?.12f:.7f);
            // Zooming out must never trail far enough to cut a traveller off at the edge.
            view.orthographicSize=Mathf.Min(maximumSize,Mathf.Max(view.orthographicSize,(bounds.extents.x+.65f)/view.aspect,bounds.extents.y+.65f));
            Vector3 target=bounds.center;
            target.y=splitHold>0?bounds.center.y+.35f:(princeFloor+foxFloor)*.5f+view.orthographicSize*.4f;
            if(session.Ending) { target=session.storyFocus.position;view.orthographicSize=Mathf.SmoothDamp(view.orthographicSize,minimumSize,ref sizeVelocity,.7f); }
            target.z=-10;
            var position=Vector3.SmoothDamp(transform.position,target,ref velocity,session.Resetting?.05f:.25f);
            if(!session.Ending)
            {
                float width=view.orthographicSize*view.aspect-.65f,height=view.orthographicSize-.65f;
                position.x=width>=bounds.extents.x?Mathf.Clamp(position.x,bounds.max.x-width,bounds.min.x+width):bounds.center.x;
                position.y=height>=bounds.extents.y?Mathf.Clamp(position.y,bounds.max.y-height,bounds.min.y+height):bounds.center.y;
            }
            transform.position=position;
        }
        void SampleFloor(PlayerController actor,ref float height)
        {
            var bounds=actor.GetComponent<Collider2D>().bounds;
            foreach(var hit in Physics2D.RaycastAll(new Vector2(bounds.center.x,bounds.min.y+.15f),Vector2.down,.45f,1<<6))
                if(!hit.collider.isTrigger && hit.normal.y>.5f && hit.collider.GetComponentInParent<RolePressurePlate>()==null)
                { height=hit.point.y;break; }
        }
    }
}
