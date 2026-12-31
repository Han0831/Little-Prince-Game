using UnityEngine;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // The first traveller holds the high paw plate while a walkable ramp unfolds.
    public class DesertDuneAssist : MonoBehaviour
    {
        public RolePressurePlate plate;
        public GameObject ramp;
        public GameObject barrier;
        public float latchX;
        bool latched;
        PlayerController supportedPrince;
        BoxCollider2D partnerStep;
        CapsuleCollider2D princeBody;
        Vector2 originalBodySize, originalBodyOffset;
        Level01Camera levelCamera;
        float originalCameraSize;

        void EnsurePartnerStep(PlayerController prince)
        {
            if (prince == null || supportedPrince == prince) return;
            RestorePartnerStep();
            supportedPrince = prince;
            var body = prince.GetComponent<Collider2D>();
            if (body == null) return;

            // The character's capsule extends a little above the visible hair.
            // Keep its feet fixed while aligning the temporary support to the art.
            princeBody = body as CapsuleCollider2D;
            if (princeBody != null)
            {
                originalBodySize = princeBody.size;
                originalBodyOffset = princeBody.offset;
                float trim = .22f / Mathf.Abs(prince.transform.lossyScale.y);
                princeBody.size = new Vector2(originalBodySize.x, originalBodySize.y - trim);
                princeBody.offset = originalBodyOffset - Vector2.up * (trim * .5f);
                Physics2D.SyncTransforms();
            }

            // A narrow, flat support at the crown makes landing reliable and lets the
            // fox's normal ground check restore both jumps. It belongs to the prince's
            // rigidbody, so it does not collide with the prince's own body.
            var step = new GameObject("Fox partner step");
            step.layer = 6;
            step.transform.SetParent(prince.transform, false);
            step.transform.position = new Vector3(body.bounds.center.x, body.bounds.max.y, prince.transform.position.z);
            partnerStep = step.AddComponent<BoxCollider2D>();
            partnerStep.size = new Vector2(0.9f, 0.1f);
        }

        void RestorePartnerStep()
        {
            if (princeBody != null) { princeBody.size = originalBodySize; princeBody.offset = originalBodyOffset; }
            if (partnerStep != null) Destroy(partnerStep.gameObject);
            princeBody = null;
            partnerStep = null;
            supportedPrince = null;
        }

        void Update()
        {
            var session = FindFirstObjectByType<Level01Session>();
            if (!latched && session != null && session.Prince != null)
            {
                EnsurePartnerStep(session.Prince);
                if (partnerStep != null)
                    partnerStep.enabled = !latched && session.Prince.transform.position.x > transform.position.x + 17f && session.Prince.transform.position.x < transform.position.x + 32f;
            }
            if (plate != null && plate.Active && session != null && session.Prince != null && session.Prince.transform.position.x >= transform.position.x + latchX && session.Prince.transform.position.y > plate.transform.position.y - 1f)
            {
                latched = true;
                RestorePartnerStep();
            }
            if (ramp != null) ramp.SetActive(latched || (plate != null && plate.Active));
            if (barrier != null) barrier.SetActive(!latched);

            if (levelCamera == null && Camera.main != null)
            {
                levelCamera = Camera.main.GetComponent<Level01Camera>();
                if (levelCamera != null) originalCameraSize = levelCamera.minimumSize;
            }
            if (levelCamera != null && session != null && session.Prince != null && session.Fox != null)
            {
                bool nearby = !latched && (Mathf.Abs(session.Prince.transform.position.x - (transform.position.x + 29.5f)) < 14f || Mathf.Abs(session.Fox.transform.position.x - (transform.position.x + 29.5f)) < 14f);
                levelCamera.minimumSize = nearby ? Mathf.Max(originalCameraSize, 8.1f) : originalCameraSize;
            }
        }

        void OnDestroy()
        {
            RestorePartnerStep();
            if (levelCamera != null) levelCamera.minimumSize = originalCameraSize;
        }
    }
}
