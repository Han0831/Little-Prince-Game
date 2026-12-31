using UnityEngine;

public class InteractObject : MonoBehaviour, IInteractable
{
    public NPCDialogue dialogueData;

    public bool CanInteract()
    {
        return true;
    }

    public void Interact()
    {
        Debug.Log("INTERACT TRIGGERED");

        var dialogue = DialogueController.Instance;

        if (dialogue == null)
            return;

        if (dialogueData == null)
            return;

        if (!dialogue.IsDialogueActive())
        {
            Debug.Log("CALLING START DIALOGUE");
            dialogue.StartDialogue(dialogueData);
        }
    }
}