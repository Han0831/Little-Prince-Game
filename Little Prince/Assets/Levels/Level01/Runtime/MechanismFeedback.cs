using UnityEngine;

namespace LittlePrince.Level01
{
    // Observe actual mechanism state; feedback never changes puzzle timing or physics.
    public class MechanismFeedback : MonoBehaviour
    {
        public AudioClip engage, release, movement, arrival;
        public AudioSource Cue { get; private set; }
        public AudioSource Motion { get; private set; }
        MechanismSignal signal;
        RisingStoneDoor door;
        VerticalStonePlatform lift;
        RotatingStoneRamp bridge;
        PullRope rope;
        CheckpointBeacon checkpoint;
        InteractionOutline outline;
        bool active, moving;
        Camera view;
        void Start()
        {
            signal=GetComponent<MechanismSignal>();door=GetComponent<RisingStoneDoor>();
            lift=GetComponent<VerticalStonePlatform>();bridge=GetComponent<RotatingStoneRamp>();
            rope=GetComponent<PullRope>();checkpoint=GetComponent<CheckpointBeacon>();
            outline=GetComponent<InteractionOutline>();view=Camera.main;
            Cue=gameObject.AddComponent<AudioSource>();Motion=gameObject.AddComponent<AudioSource>();
            foreach(var source in new[]{Cue,Motion}) { source.playOnAwake=false;source.spatialBlend=0;source.volume=0; }
            Motion.clip=movement;Motion.loop=true;
            Read(out active,out moving); // Restored/preserved state must not replay activation sounds.
        }
        void Read(out bool on,out bool travelling)
        {
            on=signal!=null && signal.Active;travelling=false;
            if(door!=null) travelling=door.Travelling;
            if(lift!=null) travelling=Mathf.Abs(lift.GetComponent<Rigidbody2D>().position.y-(lift.LowerPosition.y+(lift.Powered?lift.travelHeight:0)))>.025f;
            if(bridge!=null) travelling=Mathf.Abs(Mathf.DeltaAngle(bridge.slab.rotation,bridge.Powered?bridge.onAngle:bridge.offAngle))>.12f;
            if(rope!=null) { on=rope.IsPulling || rope.Broken;travelling=rope.IsPulling || (rope.Broken && rope.stone.bodyType==RigidbodyType2D.Dynamic); }
            if(checkpoint!=null) on=checkpoint.Saved;
        }
        void LateUpdate()
        {
            if(Cue==null)return;
            Vector3 position=rope!=null?rope.end.position:transform.position;
            if(view!=null)
            {
                var screen=view.WorldToViewportPoint(position);
                float outside=Mathf.Max(0,-screen.x,screen.x-1,-screen.y,screen.y-1);
                float audible=1-Mathf.SmoothStep(0,.3f,outside);
                float sfx=LittlePrince.UI.GameSettings.SfxVolume;Cue.volume=.55f*audible*sfx;Motion.volume=.19f*audible*sfx;
                Cue.panStereo=Motion.panStereo=Mathf.Clamp((screen.x-.5f)*1.2f,-.7f,.7f);
            }
            Read(out bool on,out bool travelling);
            if(on!=active)
            {
                var clip=on?engage:release;
                if(clip!=null)Cue.PlayOneShot(clip);
                if(outline!=null)outline.Pulse();
            }
            if(travelling && !moving && movement!=null)Motion.Play();
            if(!travelling && moving)
            {
                Motion.Stop();
                bool landed=rope==null || (rope.Broken && rope.stone.bodyType==RigidbodyType2D.Kinematic);
                bool obstructed=door!=null && door.Obstructed;
                if(landed && !obstructed)
                {
                    if(arrival!=null)Cue.PlayOneShot(arrival);
                    if(outline!=null)outline.Pulse();
                }
            }
            if(travelling && outline!=null)outline.Moving=true;
            else if(outline!=null)outline.Moving=false;
            active=on;moving=travelling;
        }
        void OnDisable() { if(Motion!=null)Motion.Stop();if(Cue!=null)Cue.Stop(); }
    }
}
