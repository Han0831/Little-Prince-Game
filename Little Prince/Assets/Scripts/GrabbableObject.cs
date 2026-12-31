using UnityEngine;

public class GrabbableObject : MonoBehaviour
{
    [Header("Grab Settings")]
    [SerializeField] private bool canUse = true;

    [Header("Use Target")]
    [SerializeField] private GameObject targetObject;
    [SerializeField] private float useRange = 1.5f;

    private Rigidbody2D rb;
    private Collider2D objectCollider;

    private Transform originalParent;
    private bool isBeingHeld;
    private Vector3 originalScale;

    private void Awake()
{
    rb = GetComponent<Rigidbody2D>();
    objectCollider = GetComponent<Collider2D>();

    originalScale = transform.localScale;
}
    public bool CanGrab()
    {
        return !isBeingHeld;
    }

    public void Grab(Transform holdPoint)
{
    isBeingHeld = true;

    originalParent = transform.parent;

    if (rb != null)
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    if (objectCollider != null)
        objectCollider.enabled = false;

    transform.SetParent(holdPoint, false);

    transform.localPosition = Vector3.zero;
    transform.localRotation = Quaternion.identity;
    transform.localScale = originalScale;
}

    public void Use(Transform player)
{
    if (!canUse)
        return;

    if (targetObject == null)
    {
        Debug.Log("No use target assigned.");
        return;
    }

    float distance = Vector2.Distance(
        player.position,
        targetObject.transform.position
    );

    Debug.Log(
        "Use distance: " +
        distance +
        " / Required: " +
        useRange
    );

    if (distance > useRange)
    {
        Debug.Log("Target is too far away.");
        return;
    }

    Debug.Log("Used item on " + targetObject.name);

    Destroy(targetObject);

    Drop();
}

    public void Drop()
{
    isBeingHeld = false;

    transform.SetParent(originalParent, true);

    transform.localScale = originalScale;

    if (rb != null)
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
    }

    if (objectCollider != null)
        objectCollider.enabled = true;
}
}