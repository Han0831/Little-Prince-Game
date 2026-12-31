using UnityEngine;
using LittlePrince.Level01;

namespace LittlePrince.Level02
{
    // Key bubble shown above the windmill when a traveller arrives, until the bridge is secured.
    public class DesertWindPrompt : MonoBehaviour, IHUDPromptSource
    {
        public DesertWindBridge wind;
        public CharacterRole role;
        public float side = 1.2f;
        public CharacterRole PromptRole => role;
        public string PromptAction => "Interact";
        public string PromptVerb => "Hold: spin windmill";
        public Vector3 PromptAnchor => wind.mill.position + new Vector3(side, 3f, 0);
        public bool PromptAvailable(PlayerController actor) => wind != null && !wind.Latched && !wind.Held &&
            Mathf.Abs(actor.transform.position.x - wind.mill.position.x) < 3.2f;
    }
}
