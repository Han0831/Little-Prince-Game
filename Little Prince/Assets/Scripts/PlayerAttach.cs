using UnityEngine;

public class PlayerAttach : MonoBehaviour
{
    [Header("Attach Settings")]
    [SerializeField] private float attachRange = 1.5f;

    [Header("Position")]
    [SerializeField] private Vector2 attachOffset = new Vector2(0f, 1f);

    private PlayerController player2;
    private PlayerController player1;

    private Rigidbody2D player2Rb;

    private bool attached;

    private void Awake()
    {
        player2 = GetComponent<PlayerController>();
        player2Rb = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        if (!attached)
            return;

        if (player1 == null)
        {
            Detach();
            return;
        }

        // Follow Player 1's position.
        transform.position =
            player1.transform.position +
            (Vector3)attachOffset;
    }

    public void TryAttach()
    {
        // Already attached = detach.
        if (attached)
        {
            Detach();
            return;
        }

        PlayerController[] players =
            FindObjectsByType<PlayerController>(
                FindObjectsSortMode.None
            );

        float closestDistance = float.MaxValue;
        PlayerController closestPlayer1 = null;

        foreach (PlayerController player in players)
        {
            if (player == player2)
                continue;

            // Player 1 has maxJumps = 1.
            if (player.GetMaxJumps() != 1)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                player.transform.position
            );

            if (distance <= attachRange &&
                distance < closestDistance)
            {
                closestDistance = distance;
                closestPlayer1 = player;
            }
        }

        if (closestPlayer1 == null)
        {
            Debug.Log("Player 1 is too far away to attach.");
            return;
        }

        Attach(closestPlayer1);
    }

    private void Attach(PlayerController target)
    {
        player1 = target;
        attached = true;

        if (player2 != null)
        {
            player2.SetExternallyLocked(true);
        }

        if (player2Rb != null)
        {
            player2Rb.linearVelocity = Vector2.zero;
        }

        // Immediately move Player 2 into position.
        transform.position =
            player1.transform.position +
            (Vector3)attachOffset;

        Debug.Log("Player 2 attached to Player 1.");
    }

    public void Detach()
    {
        if (!attached)
            return;

        attached = false;

        if (player2 != null)
        {
            player2.SetExternallyLocked(false);
        }

        player1 = null;

        Debug.Log("Player 2 detached from Player 1.");
    }

    public bool IsAttached()
    {
        return attached;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            attachRange
        );
    }
}