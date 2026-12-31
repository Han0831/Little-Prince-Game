using UnityEngine;

public class NPCInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private NPCDialogue dialogueData;

    public bool CanInteract()
    {
        return dialogueData != null;
    }

    public void Interact()
    {
        Debug.Log("NPC INTERACTED");

        if (DialogueController.Instance == null)
        {
            Debug.LogError("DialogueController not found!");
            return;
        }

        if (dialogueData == null)
        {
            Debug.LogError("NPC Dialogue is not assigned!");
            return;
        }

        DialogueController.Instance.StartDialogue(dialogueData);
    }
}