using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionDetect : MonoBehaviour
{
    private IInteractable interactableInRange;

    public void Interact(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        Debug.Log("=== INTERACT PRESSED ===");

        var dialogue = DialogueController.Instance;

        // Continue dialogue
        if (dialogue != null && dialogue.IsDialogueActive())
        {
            dialogue.NextLine();
            return;
        }

        // Interact with nearby object
        if (interactableInRange != null &&
            interactableInRange.CanInteract())
        {
            interactableInRange.Interact();
        }
        else
        {
            Debug.Log("NO INTERACTABLE IN RANGE");
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable))
        {
            interactableInRange = interactable;

            Debug.Log("Interactable entered range: " +
                      collision.gameObject.name);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable) &&
            interactable == interactableInRange)
        {
            interactableInRange = null;

            Debug.Log("Interactable left range: " +
                      collision.gameObject.name);
        }
    }
}