using UnityEngine;

namespace LittlePrince.Level01
{
    public enum CharacterRole { Prince, Fox }
    public enum SignalRule { Any, All }

    public abstract class MechanismSignal : MonoBehaviour
    {
        public abstract bool Active { get; }
        public static bool IsRole(PlayerController actor, CharacterRole role)
        {
            return actor != null && ((actor.GetMaxJumps() == 1) == (role == CharacterRole.Prince));
        }
        public static bool Read(MechanismSignal[] sources, SignalRule rule)
        {
            if (sources == null || sources.Length == 0) return false;
            bool found = false;
            foreach (var source in sources)
            {
                bool active = source != null && source.Active;
                if (rule == SignalRule.All && !active) return false;
                found |= active;
            }
            return rule == SignalRule.All || found;
        }
    }
}
