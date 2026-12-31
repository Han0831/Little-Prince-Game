using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerThrow : MonoBehaviour
{
    [Header("Throw Settings")]
    [SerializeField] private float grabRange = 2f;
    [SerializeField] private float launchForce = 12f;
    [SerializeField] private float maxThrowDistance = 10f;

    [Header("Aim Settings")]
    [SerializeField] private float aimSpeed = 2f;
    [SerializeField] private float startingAngle = 45f;

    [Header("Trajectory")]
    [SerializeField] private LineRenderer trajectory;
    [SerializeField] private int trajectoryPoints = 30;
    [SerializeField] private float trajectoryTimeStep = 0.1f;

    private PlayerController player1;
    private PlayerController player2;

    private Rigidbody2D player2Rb;

    private bool aiming = false;
    private float aimAngle;

    private PlayerInput playerInput;
    private float player2GravityScale;

    private void Awake()
    {
        player1 = GetComponent<PlayerController>();
        playerInput = GetComponent<PlayerInput>();

        if (trajectory != null)
            trajectory.enabled = false;
    }

    public void ActivateThrow()
    {
        // First press = grab Player 2
        if (!aiming)
        {
            TryGrabPlayer2();
        }
        else
        {
            // Second press = throw Player 2
            ThrowPlayer2();
        }
    }

    private void Update()
    {
        if (!aiming)
            return;

        UpdateAim();
        UpdateTrajectory();
    }

    private void TryGrabPlayer2()
    {
        PlayerController[] players =
            FindObjectsByType<PlayerController>(
                FindObjectsSortMode.None
            );

        float closestDistance = float.MaxValue;
        PlayerController closestPlayer = null;

        foreach (PlayerController player in players)
        {
            // Don't grab yourself
            if (player == player1)
                continue;

            float distance =
                Vector2.Distance(
                    transform.position,
                    player.transform.position
                );

            if (distance <= grabRange &&
                distance < closestDistance)
            {
                closestDistance = distance;
                closestPlayer = player;
            }
        }

        if (closestPlayer == null)
        {
            Debug.Log("Player 2 is too far away to grab.");
            return;
        }

        // Don't throw Player 2 while they are attached to Player 1
        PlayerAttach attachment =
            closestPlayer.GetComponent<PlayerAttach>();

        if (attachment != null &&
            attachment.IsAttached())
        {
            Debug.Log(
                "Player 2 is attached and cannot be thrown."
            );

            return;
        }

        player2 = closestPlayer;
        player2Rb = player2.GetComponent<Rigidbody2D>();

        if (player2Rb == null)
        {
            Debug.LogError("Player 2 has no Rigidbody2D!");
            player2 = null;
            return;
        }

        StartAiming();
    }

    private void StartAiming()
    {
        aiming = true;

        aimAngle = startingAngle;

        // Remember Player 2's normal gravity
        player2GravityScale =
            player2Rb.gravityScale;

        // Freeze both players
        player1.SetExternallyLocked(true);
        player2.SetExternallyLocked(true);

        // Hold Player 2 above Player 1
        player2.transform.position =
            transform.position + Vector3.up * 1f;

        if (trajectory != null)
            trajectory.enabled = true;

        Debug.Log("Grabbed Player 2. Aim!");
    }

    private void UpdateAim()
    {
        float aimInput = 0f;

        // Keyboard
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed)
                aimInput -= 1f;

            if (Keyboard.current.dKey.isPressed)
                aimInput += 1f;
        }

        // Gamepad
        if (Gamepad.current != null)
        {
            float stickX =
                Gamepad.current.leftStick.x.ReadValue();

            if (Mathf.Abs(stickX) > 0.1f)
                aimInput = stickX;
        }

        // Change angle
        aimAngle +=
            aimInput *
            aimSpeed *
            Time.deltaTime;

        // Prevent aiming completely downward
        aimAngle = Mathf.Clamp(
            aimAngle,
            15f,
            165f
        );
    }

    private void UpdateTrajectory()
    {
        if (trajectory == null ||
            player2 == null ||
            player2Rb == null)
            return;

        Vector2 startPosition =
            player2.transform.position;

        float radians =
            aimAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        );

        Vector2 velocity =
            direction * launchForce;

        Vector2 gravity =
            Physics2D.gravity *
            player2GravityScale;

        trajectory.positionCount =
            trajectoryPoints;

        for (int i = 0; i < trajectoryPoints; i++)
        {
            float time =
                i * trajectoryTimeStep;

            Vector2 position =
                startPosition +
                velocity * time +
                0.5f *
                gravity *
                time *
                time;

            trajectory.SetPosition(
                i,
                position
            );
        }
    }

    private void ThrowPlayer2()
    {
        if (player2 == null ||
            player2Rb == null)
            return;

        float radians =
            aimAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        );

        Vector2 launchVelocity =
            direction * launchForce;

        // Unlock Player 1
        player1.SetExternallyLocked(false);

        // Unlock and launch Player 2
        player2.SetExternallyLocked(false);

        player2.Launch(launchVelocity);

        aiming = false;

        if (trajectory != null)
            trajectory.enabled = false;

        player2 = null;
        player2Rb = null;

        Debug.Log("Player 2 launched!");
    }
}