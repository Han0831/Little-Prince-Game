using UnityEngine;

namespace LittlePrince.Level01
{
    [DefaultExecutionOrder(100)]
    public class LevelCharacterVisual : MonoBehaviour
    {
        public SpriteRenderer visual;

        [Header("Walking Animations")]
        public Sprite[] walkLeftFrames;
        public Sprite[] walkRightFrames;

        [Header("Jump Animations")]
        public Sprite[] jumpLeftFrames;
        public Sprite[] jumpRightFrames;

        [Header("Landing / Standing Poses")]
        public Sprite landingLeftFrame;
        public Sprite landingRightFrame;

        [Header("Animation Settings")]
        public float frameRate = 8f;

        [Header("Gliding")]
        public Sprite glideLeftFrame;
        public Sprite glideRightFrame;

        [Header("Ground Alignment")]
        [Tooltip("Keep running feet on the same ground line as the original standing sprite without changing scale.")]
        public bool alignGroundedFeet;

        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private Sprite initialSprite;
        private Sprite groundedSprite;
        private Vector2[] groundedVertices;
        private float groundedFeetOffset;
        private float frameTimer;
        private int currentFrame;
        private bool isJumping;
        private bool isGliding;

        public bool facingLeft { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            if (visual != null)
            {
                initialSprite = visual.sprite;
                if (alignGroundedFeet && initialSprite != null && bodyCollider != null)
                    groundedFeetOffset = GetVisibleFeetY() - bodyCollider.bounds.min.y;
            }
        }

        private void Update()
        {
            if (visual == null || body == null) return;

            float horizontalSpeed = body.linearVelocity.x;
            if (horizontalSpeed < -0.1f)
                facingLeft = true;
            else if (horizontalSpeed > 0.1f)
                facingLeft = false;

            if (isGliding)
            {
                SetSprite(facingLeft ? glideLeftFrame : glideRightFrame);
                return;
            }

            if (isJumping)
            {
                UpdateJumpAnimation();
                return;
            }

            if (Mathf.Abs(horizontalSpeed) > 0.1f)
            {
                PlayWalkAnimation(facingLeft ? walkLeftFrames : walkRightFrames);
            }
            else
            {
                frameTimer = 0f;
                currentFrame = 0;
                ShowStandingPose();
            }
        }

        public void SetFacingDirection(bool left)
        {
            facingLeft = left;
            frameTimer = 0f;
            currentFrame = 0;
        }

        public void PlayJumpAnimation()
        {
            isJumping = true;
            frameTimer = 0f;
            currentFrame = 0;
        }

        public void PlayLandingFrame()
        {
            isJumping = false;
            frameTimer = 0f;
            currentFrame = 0;
            if (visual != null) ShowStandingPose();
        }

        private void ShowStandingPose()
        {
            Sprite standingFrame = facingLeft ? landingLeftFrame : landingRightFrame;
            SetSprite(standingFrame != null ? standingFrame : initialSprite);
        }

        private void UpdateJumpAnimation()
        {
            Sprite[] frames = facingLeft ? jumpLeftFrames : jumpRightFrames;
            if (frames == null || frames.Length == 0) return;

            frameTimer += Time.deltaTime;
            if (frameTimer >= 1f / frameRate)
            {
                frameTimer = 0f;
                if (currentFrame < frames.Length - 1) currentFrame++;
            }

            currentFrame = Mathf.Min(currentFrame, frames.Length - 1);
            SetSprite(frames[currentFrame]);
        }

        private void PlayWalkAnimation(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0) return;

            frameTimer += Time.deltaTime;
            if (frameTimer >= 1f / frameRate)
            {
                frameTimer = 0f;
                currentFrame++;
            }

            currentFrame %= frames.Length;
            SetSprite(frames[currentFrame]);
        }

        private void SetSprite(Sprite sprite)
        {
            if (sprite != null) visual.sprite = sprite;
        }

        private void LateUpdate()
        {
            if (!alignGroundedFeet || isJumping || isGliding || visual == null || bodyCollider == null) return;
            if (visual.sprite == null) return;

            // Run after CharacterMotion has applied idle frames, bob and lean. Use
            // the visible mesh so transparent padding cannot lift the feet off the floor.
            Vector3 position = visual.transform.position;
            position.y += bodyCollider.bounds.min.y + groundedFeetOffset - GetVisibleFeetY();
            visual.transform.position = position;
        }

        private float GetVisibleFeetY()
        {
            Sprite sprite = visual.sprite;
            if (groundedSprite != sprite)
            {
                groundedSprite = sprite;
                groundedVertices = sprite.vertices;
            }

            float feetY = visual.bounds.min.y;
            if (groundedVertices.Length > 0)
            {
                feetY = float.PositiveInfinity;
                foreach (Vector2 vertex in groundedVertices)
                    feetY = Mathf.Min(feetY, visual.transform.TransformPoint(vertex).y);
            }

            return feetY;
        }

        public void SetGliding(bool gliding)
        {
            isGliding = gliding;
        }
    }
}
