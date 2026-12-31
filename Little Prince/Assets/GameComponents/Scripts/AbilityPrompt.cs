using UnityEngine;

namespace LittlePrince.Level01
{
    // Teaches a movement ability: shows a key bubble while the right traveller stands in a stretch of the level.
    public class AbilityPrompt : MonoBehaviour, IHUDPromptSource
    {
        public CharacterRole role;
        public string action = "Jump";
        public string verb = "Double jump";
        public Vector2 anchor;               // Local position of the bubble.
        public Rect area;                    // Local region the traveller must be inside.
        public CharacterRole PromptRole => role;
        public string PromptAction => action;
        public string PromptVerb => verb;
        public Vector3 PromptAnchor => transform.TransformPoint(anchor);
        public bool PromptAvailable(PlayerController actor) => actor != null && area.Contains((Vector2)transform.InverseTransformPoint(actor.transform.position));
    }
}
