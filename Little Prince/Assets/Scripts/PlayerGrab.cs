using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerGrab : MonoBehaviour
{
    [Header("Grab Settings")]
    [SerializeField] private float grabRange = 1.5f;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private LayerMask grabbableLayer;

    [Header("Hold Settings")]
    [SerializeField] private float holdTime = 0.4f;

    private GrabbableObject heldObject;

    private bool grabButtonHeld;
    private float buttonHoldTimer;
    private bool holdTriggered;

    public void Grab(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            grabButtonHeld = true;
            buttonHoldTimer = 0f;
            holdTriggered = false;

            Debug.Log("GRAB BUTTON PRESSED");
        }

        if (context.canceled)
        {
            grabButtonHeld = false;

            if (holdTriggered)
            {
                buttonHoldTimer = 0f;
                return;
            }

            // TAP
            if (heldObject != null)
            {
                Debug.Log("Trying to use held object.");
                heldObject.Use(transform);
            }
            else
            {
                TryGrab();
            }

            buttonHoldTimer = 0f;
        }
    }

    private void Update()
    {
        if (!grabButtonHeld || holdTriggered)
            return;

        buttonHoldTimer += Time.deltaTime;

        if (buttonHoldTimer >= holdTime)
        {
            holdTriggered = true;

            // HOLD = DROP
            if (heldObject != null)
            {
                Drop();
            }
        }
    }

    private void TryGrab()
    {
        Debug.Log("Trying to grab...");

        Collider2D[] objects = Physics2D.OverlapCircleAll(
            transform.position,
            grabRange,
            grabbableLayer
        );

        Debug.Log("Objects found: " + objects.Length);

        GrabbableObject closestObject = null;
        float closestDistance = float.MaxValue;

        foreach (Collider2D collider in objects)
        {
            Debug.Log("Checking: " + collider.name);

            GrabbableObject grabbable =
                collider.GetComponentInParent<GrabbableObject>();

            if (grabbable == null)
                continue;

            if (!grabbable.CanGrab())
                continue;

            float distance = Vector2.Distance(
                transform.position,
                grabbable.transform.position
            );

            Debug.Log(
                "Found grabbable: " +
                grabbable.name +
                " Distance: " +
                distance
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestObject = grabbable;
            }
        }

        if (closestObject == null)
        {
            Debug.Log("NOTHING TO GRAB");
            return;
        }

        if (holdPoint == null)
        {
            Debug.LogError("HOLD POINT IS NOT ASSIGNED!");
            return;
        }

        heldObject = closestObject;

        heldObject.Grab(holdPoint);

        Debug.Log("SUCCESSFULLY GRABBED " + heldObject.name);
    }

    private void Drop()
    {
        if (heldObject == null)
            return;

        Debug.Log("Dropped " + heldObject.name);

        heldObject.Drop();
        heldObject = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            grabRange
        );
    }
}