using UnityEngine;
using UnityEngine.InputSystem;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Prince digs away the sand to reveal Fox's paw plate, which then powers the gate.
    public class DesertBuriedPlate : MonoBehaviour, IHUDPromptSource
    {
        public RolePressurePlate plate;
        public GameObject mound;
        public float digDistance = 2.8f;
        public float digDuration = .45f;
        public bool Uncovered { get; private set; }

        public CharacterRole PromptRole => CharacterRole.Prince;
        public string PromptAction => "Interact";
        public string PromptVerb => "Dig sand";
        public Vector3 PromptAnchor => (mound != null ? mound.transform.position : transform.position) + Vector3.up * 2.2f;
        public bool PromptAvailable(PlayerController actor) => !Uncovered && InReach(actor);

        Collider2D plateTrigger;
        Vector3 moundScale;
        float dig = -1;

        void Awake()
        {
            if (mound != null) moundScale = mound.transform.localScale;
            if (plate == null) return;
            // Hide the plate, its art and Fox's badge, and stop it sensing anyone until it is dug out.
            plateTrigger = plate.GetComponent<Collider2D>();
            if (plateTrigger != null) plateTrigger.enabled = false;
            plate.enabled = false;
            foreach (Transform child in plate.transform) child.gameObject.SetActive(false);
        }

        bool InReach(PlayerController actor) => actor != null && plate != null &&
            Vector2.Distance(actor.transform.position, PlateCentre) <= digDistance;

        Vector2 PlateCentre => mound != null ? mound.transform.position : plate.transform.position;

        void Update()
        {
            if (dig >= 0) { Dig(); return; }
            if (Uncovered || plate == null) return;
            var session = FindFirstObjectByType<Level01Session>();
            var prince = session != null ? session.Prince : null;
            if (!InReach(prince)) return;
            var input = prince.GetComponent<PlayerInput>();
            var action = input != null ? input.actions.FindAction("Interact") : null;
            if (action == null || !action.WasPressedThisFrame()) return;
            Uncovered = true;
            dig = 0;
        }

        // The mound sinks into the ground, then the paw plate rises out of the sand.
        void Dig()
        {
            dig += Time.deltaTime / digDuration;
            float t = Mathf.Clamp01(dig);
            if (mound != null) mound.transform.localScale = new Vector3(moundScale.x * (1 + t * .15f), moundScale.y * (1 - t), moundScale.z);
            if (t < 1) return;
            dig = -1;
            if (mound != null) mound.SetActive(false);
            foreach (Transform child in plate.transform) child.gameObject.SetActive(true);
            plate.enabled = true;
            if (plateTrigger != null) plateTrigger.enabled = true;
        }
    }
}
