
using UnityEngine;

namespace LittlePrince.Level01
{
    public class CharacterMotion : MonoBehaviour
    {
        public SpriteRenderer visual;

        [Header("Idle Animations")]
        public Sprite[] idleLeftFrames;
        public Sprite[] idleRightFrames;

        public bool prince;
        public bool pulling;

        [Header("Animation Settings")]
        [SerializeField] private float timeUntilIdle = 5f;
        [SerializeField] private float animationSpeed = 5f;

        private Rigidbody2D body;
        private Vector3 rest;

        private float idleTimer;
        private float frameTimer;
        private int currentFrame;

        private bool isPlayingIdle;
        private bool facingLeft;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            rest = visual.transform.localPosition;
        }

        void LateUpdate()
        {
            float speed = Mathf.Abs(body.linearVelocity.x);

            // Update facing direction
            if (body.linearVelocity.x < -0.1f)
                facingLeft = true;
            else if (body.linearVelocity.x > 0.1f)
                facingLeft = false;

            bool isIdle = speed < 0.1f &&
                          Mathf.Abs(body.linearVelocity.y) < 0.25f &&
                          !pulling;

            Sprite[] frames = facingLeft
                ? idleLeftFrames
                : idleRightFrames;

            if (prince && isIdle && frames != null && frames.Length > 0)
            {
                if (!isPlayingIdle)
                {
                    idleTimer += Time.deltaTime;

                    if (idleTimer >= timeUntilIdle)
                    {
                        isPlayingIdle = true;
                        currentFrame = 0;
                        frameTimer = 0f;
                    }
                }
                else
                {
                    frameTimer += Time.deltaTime;

                    if (frameTimer >= 1f / animationSpeed)
                    {
                        frameTimer = 0f;
                        currentFrame++;

                        if (currentFrame >= frames.Length)
                        {
                            isPlayingIdle = false;
                            idleTimer = 0f;
                            currentFrame = frames.Length - 1;
                        }
                    }
                }

                if (isPlayingIdle)
                {
                    visual.sprite = frames[currentFrame];
                }
                else if (idleTimer == 0f)
                {
                    visual.sprite = frames[frames.Length - 1];
                }
            }
            else
            {
                idleTimer = 0f;
                frameTimer = 0f;
                currentFrame = 0;
                isPlayingIdle = false;
            }

            float bob = speed > 0.1f &&
                        Mathf.Abs(body.linearVelocity.y) < 0.25f
                ? Mathf.Sin(Time.time * 18) * 0.02f
                : 0;

            visual.transform.localPosition =
                rest + Vector3.up * (pulling ? -0.07f : bob);

            float lean = pulling ? -12 :
                body.linearVelocity.y < -1.7f && prince ? -7 :
                speed > 0.1f ? Mathf.Sin(Time.time * 18) * 2 : 0;

            visual.transform.localRotation =
                Quaternion.Euler(0, 0, visual.flipX ? -lean : lean);

            pulling = false;
        }
    }
}
