public interface ICharacterInteractable
{
    bool CanInteract(PlayerController actor);
    void Interact(PlayerController actor);
}
