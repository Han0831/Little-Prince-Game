using UnityEngine;

namespace LittlePrince.Level02
{
    // Keep the overlapping surface art inside its own physical span, including at cliff edges.
    [ExecuteAlways]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class DesertGroundVisual : MonoBehaviour
    {
        public SpriteRenderer[] surfaceTiles;
        BoxCollider2D ground;
        MaterialPropertyBlock properties;
        Matrix4x4 lastTransform;

        void OnEnable() { Refresh(); }
        void OnValidate() { if (isActiveAndEnabled) Refresh(); }
        void LateUpdate()
        {
            if (lastTransform != transform.localToWorldMatrix) Refresh();
        }
        void Refresh()
        {
            if (ground == null) ground = GetComponent<BoxCollider2D>();
            if (ground == null || surfaceTiles == null) return;
            if (properties == null) properties = new MaterialPropertyBlock();
            float left = transform.TransformPoint(new Vector3(ground.offset.x - ground.size.x * .5f, 0, 0)).x;
            float right = transform.TransformPoint(new Vector3(ground.offset.x + ground.size.x * .5f, 0, 0)).x;
            if (left > right) { float swap = left; left = right; right = swap; }
            foreach (var tile in surfaceTiles)
            {
                if (tile == null) continue;
                tile.GetPropertyBlock(properties);
                properties.SetVector("_ClipRect", new Vector4(left, -100000, right, 100000));
                tile.SetPropertyBlock(properties);
            }
            lastTransform = transform.localToWorldMatrix;
        }
    }
}
