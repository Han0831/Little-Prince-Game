using UnityEngine;
using UnityEngine.InputSystem;
namespace LittlePrince.Level01
{
    // Derives from the existing bite target so the fox's existing range detection still works.
    public class PullRope : Biteablerope, IHUDPromptSource
    {
        public CharacterRole PromptRole => CharacterRole.Fox;
        public string PromptAction => "Special 1";
        public string PromptVerb => "Hold to pull";
        public Vector3 PromptAnchor => end.position + Vector3.up * 1.6f;
        public bool PromptAvailable(PlayerController actor) =>
            !Broken && MechanismSignal.IsRole(actor, CharacterRole.Fox) && Vector2.Distance(actor.transform.position, end.position) < 2f;
        public Rigidbody2D stone;
        public Transform anchor, end;
        public LineRenderer rope;
        public Transform grip, attachment;
        public bool IsPulling { get; private set; }
        public float landingOffsetY = -0.25f;
        public float landingY { get; private set; }
        public float pullDuration = 0.6f;
        public bool Broken { get; private set; }
        float pull;

        Vector3 bottomRest;
        void Awake() { bottomRest = end.localPosition; landingY = transform.position.y + landingOffsetY; }
        void Start() { UpdateVisual(false); }
        public override bool CanBite() => !Broken;
        public override void Bite() { } // The held action, rather than a tap, completes the pull.
        void Update()
        {
            if (Broken)
            {
                IsPulling=false;
                if (stone.bodyType == RigidbodyType2D.Dynamic && stone.position.y <= landingY + 0.06f)
                {
                    stone.position = new Vector2(stone.position.x, landingY);
                    stone.linearVelocity = Vector2.zero;
                    stone.bodyType = RigidbodyType2D.Kinematic;
                }
                UpdateVisual(true);
                return;
            }
            bool held = false;
            foreach (var actor in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
                if (actor.GetMaxJumps() > 1 && Vector2.Distance(actor.transform.position, end.position) < 2f)
                {
                    var input = actor.GetComponent<PlayerInput>();
                    bool pulling = input != null && input.actions["Special 1"].IsPressed();
                    held |= pulling;
                    if (pulling && actor.TryGetComponent<CharacterMotion>(out var motion))
{
    motion.pulling = true;

    bool faceLeft = actor.transform.position.x > end.position.x;

    motion.visual.flipX = faceLeft;

    if (actor.TryGetComponent<LevelCharacterVisual>(out var characterVisual))
    {
        characterVisual.SetFacingDirection(faceLeft);
    }
}
                }
            IsPulling=held;
            pull = held ? Mathf.Min(pullDuration, pull+Time.deltaTime) : Mathf.Max(0, pull-Time.deltaTime*2);
            end.localPosition = bottomRest + Vector3.down * (pull/pullDuration*0.35f);
            UpdateVisual(false);
            if (pull >= pullDuration)
            {
                Broken = true;
                // Keep the rope visible after the pull so its state remains readable.
                stone.bodyType = RigidbodyType2D.Dynamic;
                stone.simulated = true;
                stone.WakeUp();
            }
        }
        void UpdateVisual(bool locked)
        {
            if(rope==null)return;
            int points=rope.positionCount,half=points/2;
            Vector3 top=attachment!=null?attachment.position:(Vector3)(stone.position+Vector2.up*.25f);
            float ratio=pullDuration<=0?1:pull/pullDuration;
            for(int i=0;i<points;i++)
            {
                Vector3 point;
                if(i<=half)
                {
                    float t=i/(float)half;point=Vector3.Lerp(top,anchor.position,t);
                    point.y-=Mathf.Sin(t*Mathf.PI)*Mathf.Lerp(.17f,.04f,ratio);
                }
                else
                {
                    float t=(i-half)/(float)(points-1-half);point=Vector3.Lerp(anchor.position,end.position,t);
                    point.x+=Mathf.Sin(t*Mathf.PI)*Mathf.Sin(Time.time*2.4f)*.045f*(locked?0:1);
                }
                rope.SetPosition(i,point);
            }
            rope.startWidth=rope.endWidth=Mathf.Lerp(.15f,.12f,ratio);
            if(grip!=null)grip.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*3f)*3f*(locked?0:1));
        }
    }
}
