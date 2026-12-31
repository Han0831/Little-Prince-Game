using UnityEngine;

public class Zipline : MonoBehaviour
{
    [Header("Zipline Path")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Header("Settings")]
    [SerializeField] private float rideSpeed = 6f;
    [SerializeField] private float grabRange = 1.5f;

    private PlayerController ridingPlayer;
    private Rigidbody2D playerRb;

    private bool riding;
    private float progress;

    private void Update()
    {
        if (!riding)
            return;

        if (ridingPlayer == null || playerRb == null)
        {
            StopRide();
            return;
        }

        MovePlayerAlongZipline();
    }

    public bool CanRide(PlayerController player)
    {
        if (player == null)
            return false;

        // Only Player 1
        if (player.GetMaxJumps() != 1)
            return false;

        if (riding)
            return false;

        if (startPoint == null || endPoint == null)
            return false;

        float distance = DistanceToZipline(
            player.transform.position
        );

        return distance <= grabRange;
    }

    public void StartRide(PlayerController player)
    {
        if (!CanRide(player))
            return;

        ridingPlayer = player;
        playerRb = player.GetComponent<Rigidbody2D>();

        if (playerRb == null)
        {
            ridingPlayer = null;
            return;
        }

        progress = FindClosestProgress(
            player.transform.position
        );

        riding = true;

        player.SetExternallyLocked(true);

        // Put player directly on the zipline.
        Vector2 position = Vector2.Lerp(
            startPoint.position,
            endPoint.position,
            progress
        );

        playerRb.position = position;

        Debug.Log("Player 1 grabbed the zipline.");
    }

    public void StopRide()
    {
        if (!riding)
            return;

        riding = false;

        if (ridingPlayer != null)
        {
            ridingPlayer.SetExternallyLocked(false);
        }

        ridingPlayer = null;
        playerRb = null;

        Debug.Log("Player 1 released the zipline.");
    }

    public bool IsRiding(PlayerController player)
    {
        return riding && ridingPlayer == player;
    }

    private void MovePlayerAlongZipline()
    {
        Vector2 start = startPoint.position;
        Vector2 end = endPoint.position;

        float distance = Vector2.Distance(start, end);

        if (distance <= 0.01f)
        {
            StopRide();
            return;
        }

        // Always travel from Start → End.
        progress += (rideSpeed / distance) * Time.deltaTime;

        progress = Mathf.Clamp01(progress);

        Vector2 newPosition = Vector2.Lerp(
            start,
            end,
            progress
        );

        playerRb.position = newPosition;

        // Reached the end.
        if (progress >= 1f)
        {
            StopRide();
        }
    }

    private float FindClosestProgress(Vector2 position)
    {
        Vector2 start = startPoint.position;
        Vector2 end = endPoint.position;

        Vector2 line = end - start;

        float lengthSquared = line.sqrMagnitude;

        if (lengthSquared <= 0.0001f)
            return 0f;

        float progress = Vector2.Dot(
            position - start,
            line
        ) / lengthSquared;

        return Mathf.Clamp01(progress);
    }

    private float DistanceToZipline(Vector2 position)
    {
        Vector2 start = startPoint.position;
        Vector2 end = endPoint.position;

        Vector2 line = end - start;

        float lengthSquared = line.sqrMagnitude;

        if (lengthSquared <= 0.0001f)
            return Vector2.Distance(position, start);

        float progress = Vector2.Dot(
            position - start,
            line
        ) / lengthSquared;

        progress = Mathf.Clamp01(progress);

        Vector2 closestPoint = Vector2.Lerp(
            start,
            end,
            progress
        );

        return Vector2.Distance(
            position,
            closestPoint
        );
    }

    private void OnDrawGizmos()
    {
        if (startPoint == null || endPoint == null)
            return;

        Gizmos.DrawLine(
            startPoint.position,
            endPoint.position
        );

        Gizmos.DrawWireSphere(
            startPoint.position,
            grabRange
        );

        Gizmos.DrawWireSphere(
            endPoint.position,
            grabRange
        );
    }
}