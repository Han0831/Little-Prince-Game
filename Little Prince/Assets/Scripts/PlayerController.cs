using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using LittlePrince.Level01;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 7f;

    [Header("Jump Settings")]
    [SerializeField] private int maxJumps = 2;
    [SerializeField] private float jumpGravityMultiplier = 1f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;

    [Header("Glide Settings")]
    [SerializeField] private float glideFallSpeed = 1.5f;

    [Header("Ground Detection")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Weight")]
    [SerializeField] private float playerWeight = 1f;

    [SerializeField] private TextMeshProUGUI label;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private float normalGravityScale;

    private int jumpsRemaining;
    private bool isGrounded;
    private bool jumpHeld;
    private bool externallyLocked;
    private bool beingThrown;
    private Biteablerope biteableRopeInRange;

    private IInteractable interactableInRange;
    private LevelCharacterVisual characterVisual;

    private void Awake()
{
    characterVisual = GetComponent<LevelCharacterVisual>();
    rb = GetComponent<Rigidbody2D>();

    normalGravityScale = rb.gravityScale * jumpGravityMultiplier;
    rb.gravityScale = normalGravityScale;

    jumpsRemaining = maxJumps;
    
}

    public void Move(InputAction.CallbackContext context)
{
    Vector2 input = context.ReadValue<Vector2>();

    if (DialogueController.Instance != null &&
        DialogueController.Instance.IsDialogueActive())
    {
        moveInput = Vector2.zero;
        return;
    }

    moveInput = input;
}

    public void Jump(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            jumpHeld = false;
            return;
        }
        if (!context.performed)
            return;

        if (externallyLocked)
    return;

        // Don't jump during dialogue
        if (DialogueController.Instance != null &&
            DialogueController.Instance.IsDialogueActive())
        {
            return;
        }

        // PLAYER 1
        if (maxJumps == 1)
        {
            jumpHeld = true;
            if (!isGrounded)
                return;

            // Normal jump
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );
            if (characterVisual != null)
    characterVisual.PlayJumpAnimation();

            isGrounded = false;
            jumpsRemaining = 0;

            return;
        }

        // PLAYER 2 / DOUBLE JUMP
if (jumpsRemaining <= 0)
    return;

rb.linearVelocity = new Vector2(
    rb.linearVelocity.x,
    jumpForce
);

jumpsRemaining--;
isGrounded = false;

if (characterVisual != null)
    characterVisual.PlayJumpAnimation();
    }

    public void SetLabel(string playerLabel)
    {
        if (label != null)
            label.text = playerLabel;
    }

    public float GetWeight()
    {
        return playerWeight;
    }

    public void Interact(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        // If dialogue is already open, continue it
        if (DialogueController.Instance != null &&
            DialogueController.Instance.IsDialogueActive())
        {
            DialogueController.Instance.NextLine();
            return;
        }

        // Role-specific mechanisms must receive the actor who pressed Interact.
        if (interactableInRange is ICharacterInteractable mechanism)
        {
            if (mechanism.CanInteract(this)) mechanism.Interact(this);
            return;
        }

        // Otherwise interact with nearby NPC/object
        if (interactableInRange != null &&
            interactableInRange.CanInteract())
        {
            interactableInRange.Interact();
        }
        else
        {
            Debug.Log("No interactable in range.");
        }
    }

    private void FixedUpdate()
{
    if (externallyLocked)
    {
        rb.linearVelocity = Vector2.zero;
        return;
    }

    if (beingThrown)
    {
        CheckGround();

        // Do NOT modify velocity while being thrown.
        // Rigidbody2D handles the trajectory naturally.

        if (isGrounded && rb.linearVelocity.y <= 0)
        {
            beingThrown = false;
        }

        return;
    }

    if (DialogueController.Instance != null &&
        DialogueController.Instance.IsDialogueActive())
    {
        moveInput = Vector2.zero;

        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );

        return;
    }

    rb.linearVelocity = new Vector2(
        moveInput.x * speed,
        rb.linearVelocity.y
    );

    CheckGround();

    bool shouldGlide =
    maxJumps == 1 &&
    jumpHeld &&
    !isGrounded &&
    rb.linearVelocity.y < 0;

if (characterVisual != null)
    characterVisual.SetGliding(shouldGlide);

if (shouldGlide)
{
    rb.linearVelocity = new Vector2(
        rb.linearVelocity.x,
        -glideFallSpeed
    );
}
else if (rb.linearVelocity.y < 0f)
{
    rb.AddForce(
        Physics2D.gravity *
        rb.mass *
        normalGravityScale *
        (fallGravityMultiplier - 1f)
    );
}
}
public Vector2 GetMoveInput()
{
    return moveInput;
}

    private void CheckGround()
    {
        if (groundCheck == null)
            return;

        bool groundedNow = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );

        groundedNow = groundedNow && rb.linearVelocity.y <= 0.2f;

        if (groundedNow && !isGrounded)
{
    isGrounded = true;
    jumpsRemaining = maxJumps;

    if (characterVisual != null)
        characterVisual.PlayLandingFrame();
}
        else if (!groundedNow)
        {
            isGrounded = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
{
    if (other.TryGetComponent(out IInteractable interactable))
    {
        interactableInRange = interactable;
    }

    Biteablerope rope = other.GetComponentInParent<Biteablerope>();

    if (rope != null)
    {
        biteableRopeInRange = rope;
        Debug.Log("Rope in bite range.");
    }
}

private void OnTriggerExit2D(Collider2D other)
{
    if (other.TryGetComponent(out IInteractable interactable) &&
        interactable == interactableInRange)
    {
        interactableInRange = null;
    }

    Biteablerope rope = other.GetComponentInParent<Biteablerope>();

    if (rope != null && rope == biteableRopeInRange)
    {
        biteableRopeInRange = null;
        Debug.Log("Left bite range.");
    }
}

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.DrawWireCube(
            groundCheck.position,
            groundCheckSize
        );
    }
    public void Special(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    if (DialogueController.Instance != null &&
        DialogueController.Instance.IsDialogueActive())
    {
        return;
    }

    // Player 1
    if (maxJumps == 1)
    {
        Player1Special();
        return;
    }

    // Player 2
    Player2Special();
}

private void Player1Special()
{
    PlayerThrow throwAbility =
        GetComponent<PlayerThrow>();

    if (throwAbility != null)
    {
        throwAbility.ActivateThrow();
    }
}

private void Player2Special()
{
    if (biteableRopeInRange != null &&
        biteableRopeInRange.CanBite())
    {
        biteableRopeInRange.Bite();
    }
}
public void SetExternallyLocked(bool locked)
{
    externallyLocked = locked;

    if (locked)
    {
        jumpHeld = false;
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;
    }
    else
    {
        rb.gravityScale = normalGravityScale;
    }
}
public void Launch(Vector2 velocity)
{
    beingThrown = true;

    isGrounded = false;
    jumpHeld = false;

    rb.gravityScale = normalGravityScale;
    rb.linearVelocity = velocity;
}

public int GetMaxJumps()
{
    return maxJumps;
}
public void Zipline(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    // Only Player 1
    if (maxJumps != 1)
        return;

    if (DialogueController.Instance != null &&
        DialogueController.Instance.IsDialogueActive())
    {
        return;
    }

    Zipline[] ziplines = FindObjectsByType<Zipline>(
        FindObjectsSortMode.None
    );

    foreach (Zipline zipline in ziplines)
    {
        if (zipline.CanRide(this))
        {
            zipline.StartRide(this);
            return;
        }
    }

    Debug.Log("No zipline nearby.");
}
public void Special2(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    // Only Player 2
    if (maxJumps <= 1)
        return;

    if (DialogueController.Instance != null &&
        DialogueController.Instance.IsDialogueActive())
    {
        return;
    }

    PlayerAttach attach =
        GetComponent<PlayerAttach>();

    if (attach != null)
    {
        attach.TryAttach();
    }
}
}
