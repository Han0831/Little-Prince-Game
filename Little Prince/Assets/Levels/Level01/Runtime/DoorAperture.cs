using UnityEngine;

namespace LittlePrince.Level01
{
    // The rising slab disappears into its fixed arch instead of floating above it.
    public class DoorAperture : MonoBehaviour
    {
        public Renderer slab;
        public float height = 3.15f;
        MaterialPropertyBlock properties;
        void LateUpdate()
        {
            if (slab == null) return;
            if (properties == null) properties = new MaterialPropertyBlock();
            var moving = slab.transform.parent;
            foreach(var renderer in moving.GetComponentsInChildren<Renderer>())
            {
                renderer.GetPropertyBlock(properties);
                properties.SetVector("_ClipRect", new Vector4(transform.position.x-3,
                    transform.position.y-.03f, transform.position.x+3, transform.position.y+height));
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}
