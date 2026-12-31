using UnityEngine;

namespace LittlePrince.Level01
{
    public class PrinceLever : MechanismSignal, IInteractable, ICharacterInteractable, IHUDPromptSource
    {
        public CharacterRole PromptRole => CharacterRole.Prince;
        public string PromptAction => "Interact";
        public string PromptVerb => activated ? "Reset lever" : "Pull lever";
        public Vector3 PromptAnchor => transform.position + Vector3.up * 2.4f;
        public bool PromptAvailable(PlayerController actor) => CanInteract(actor);
        public bool activated;
        public Transform handle;
        [Tooltip("Pre-turned handle drawings from offAngle to onAngle; when set they are swapped instead of rotating the handle.")]
        public GameObject[] handleFrames;
        public SpriteRenderer indicator;
        public float interactionDistance = 3f;
        public float offAngle = 0f;
        public float onAngle = -65f;
        public override bool Active => activated;
        public bool CanInteract(PlayerController actor) => IsRole(actor, CharacterRole.Prince) &&
            Vector2.Distance(actor.transform.position, transform.position) <= interactionDistance;
        public void Interact(PlayerController actor) { if (CanInteract(actor)) activated = !activated; }
        // Actor-free legacy calls are intentionally ignored.
        public bool CanInteract() => false;
        public void Interact() { }
        float turn;
        void Update()
        {
            if (handleFrames != null && handleFrames.Length > 0)
            {
                // Same pace as the rotating handle: 120 degrees per second.
                turn = Mathf.MoveTowards(turn, activated ? 1 : 0, 120f * Time.deltaTime / Mathf.Max(1, Mathf.Abs(onAngle - offAngle)));
                int shown = Mathf.RoundToInt(turn * (handleFrames.Length - 1));
                for (int i = 0; i < handleFrames.Length; i++) if (handleFrames[i] != null && handleFrames[i].activeSelf != (i == shown)) handleFrames[i].SetActive(i == shown);
            }
            else if (handle != null) handle.localRotation = Quaternion.RotateTowards(handle.localRotation,
                Quaternion.Euler(0, 0, activated ? onAngle : offAngle), 120f * Time.deltaTime);
            if (indicator != null) indicator.color = activated ? new Color(1, 0.89f, 0.43f) : new Color(0.37f, 0.46f, 0.6f);
        }
    }
}
