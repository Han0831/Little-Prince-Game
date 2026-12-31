using UnityEngine;
using UnityEngine.InputSystem;

namespace LittlePrince.Level01
{
    public class BiteAnimation : MonoBehaviour
    {
        public SpriteRenderer visual;

        [Header("Bite Animations")]
        public Sprite[] kLeftFrames;
        public Sprite[] kRightFrames;

        [Header("Animation Settings")]
        public float frameRate = 8f;

        private Rigidbody2D body;
        private float frameTimer;
        private int currentFrame;
        private bool facingLeft;
        private bool wasHoldingK;

        public LevelCharacterVisual characterVisual;
        public Transform target;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        void Update()
        {
            if (visual == null || body == null ||
                characterVisual == null) return;

            bool holdingK = Keyboard.current != null &&
                            Keyboard.current.kKey.isPressed;

            if (!holdingK)
            {
                frameTimer = 0f;
                currentFrame = 0;
                wasHoldingK = false;
                return;
            }

            if (!wasHoldingK)
            {
                if (target != null)
                {
                    facingLeft = target.position.x < transform.position.x;
                    characterVisual.SetFacingDirection(facingLeft);
                }
                else
                {
                    facingLeft = characterVisual.facingLeft;
                }

                wasHoldingK = true;
                frameTimer = 0f;
                currentFrame = 0;
            }

            body.linearVelocity = new Vector2(
                0f,
                body.linearVelocity.y
            );

            Sprite[] frames = facingLeft
                ? kLeftFrames
                : kRightFrames;

            if (frames == null || frames.Length == 0) return;

            frameTimer += Time.deltaTime;

            if (frameTimer >= 1f / frameRate)
            {
                frameTimer = 0f;
                currentFrame++;

                if (currentFrame >= frames.Length)
                    currentFrame = 0;
            }

            visual.sprite = frames[currentFrame];
        }
    }
}