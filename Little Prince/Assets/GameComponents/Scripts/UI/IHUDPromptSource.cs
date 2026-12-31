using UnityEngine;

namespace LittlePrince.Level01
{
    // A mechanism that shows a key bubble on the HUD when the right traveller can use it.
    public interface IHUDPromptSource
    {
        CharacterRole PromptRole { get; }
        string PromptAction { get; }   // Input action name, e.g. "Interact".
        string PromptVerb { get; }     // Short label beside the key, e.g. "Pull lever".
        Vector3 PromptAnchor { get; }  // World position the bubble sits above.
        bool PromptAvailable(PlayerController actor);
    }
}
