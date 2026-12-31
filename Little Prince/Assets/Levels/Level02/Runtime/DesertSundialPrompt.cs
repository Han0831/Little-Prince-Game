using UnityEngine;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Key bubble above each traveller's own sundial until the pair has aligned them.
    public class DesertSundialPrompt : MonoBehaviour, IHUDPromptSource
    {
        public DesertSundial sundial;
        public CharacterRole role;
        public float height = 3f;
        float DialX => role == CharacterRole.Prince ? sundial.princeX : sundial.foxX;
        public CharacterRole PromptRole => role;
        public string PromptAction => "Interact";
        public string PromptVerb => Holding ? "Keep holding" : "Hold together";
        public Vector3 PromptAnchor => new Vector3(sundial.transform.position.x + DialX, sundial.DialBase(DialX) + height, 0);
        bool Holding => role == CharacterRole.Prince ? sundial.PrinceHolding : sundial.FoxHolding;
        public bool PromptAvailable(PlayerController actor) => sundial != null && !sundial.Complete && sundial.Near(actor, DialX);
    }
}
