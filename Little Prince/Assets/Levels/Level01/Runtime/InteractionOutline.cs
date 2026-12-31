using UnityEngine;

namespace LittlePrince.Level01
{
    public class InteractionOutline : MonoBehaviour
    {
        Renderer[] visuals;
        MaterialPropertyBlock properties;
        float glow, pulse;
        public bool Moving { get; set; }
        public void Pulse() { pulse=1f; }
        void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>();
            properties = new MaterialPropertyBlock();
        }
        void Update()
        {
            bool active = false;
            bool persistentHint = TryGetComponent<RolePressurePlate>(out var plate);
            if (TryGetComponent<MechanismSignal>(out var signal)) active = signal.Active;
            if (TryGetComponent<RisingStoneDoor>(out var door)) active = door.Powered;
            if (TryGetComponent<VerticalStonePlatform>(out var lift)) active = lift.Powered;
            if (TryGetComponent<RotatingStoneRamp>(out var bridge)) active = bridge.Powered;
            if (TryGetComponent<PullRope>(out var rope)) active = rope.IsPulling;
            if(TryGetComponent<CheckpointBeacon>(out var checkpoint)) active=checkpoint.Saved;
            pulse=Mathf.MoveTowards(pulse,0,Time.deltaTime*1.8f);
            float targetGlow = active ? .85f : persistentHint ? .42f + Mathf.Sin(Time.time * 3f) * .10f : 0f;
            targetGlow=Mathf.Max(targetGlow,pulse,Moving?.5f:0);
            if(checkpoint!=null && checkpoint.Saved)targetGlow=Mathf.Max(pulse,.18f);
            glow = Mathf.MoveTowards(glow, targetGlow, Time.deltaTime * 3);
            // A script reload during play mode clears these without calling Awake again.
            visuals ??= GetComponentsInChildren<Renderer>();
            properties ??= new MaterialPropertyBlock();
            foreach (var visual in visuals)
            {
                visual.GetPropertyBlock(properties);
                properties.SetFloat("_Glow", glow);
                visual.SetPropertyBlock(properties);
            }
        }
    }
}
