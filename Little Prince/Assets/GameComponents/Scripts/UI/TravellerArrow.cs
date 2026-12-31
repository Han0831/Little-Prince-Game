using UnityEngine;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // Edge marker for a traveller the camera cannot show: their portrait pinned to the screen edge,
    // with an arrow pointing the way to them.
    public class TravellerArrow : MonoBehaviour
    {
        public CanvasGroup group;
        public Image frame, portrait, arrow;
        public RectTransform pointer;
        public float edgeInset = 52;

        public void Track(Transform target, Camera view, RectTransform layer, LevelUIConfig.Traveller info, bool allowed)
        {
            bool show = false;
            if (allowed && target != null && view != null)
            {
                // Aim at the body's middle rather than the feet pivot.
                Vector3 point = view.WorldToViewportPoint(target.position + Vector3.up);
                show = point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1;
                if (show)
                {
                    var rect = layer.rect;
                    var direction = new Vector2((point.x - .5f) * rect.width, (point.y - .5f) * rect.height);
                    float reachX = rect.width * .5f - edgeInset, reachY = rect.height * .5f - edgeInset;
                    float fit = Mathf.Min(reachX / Mathf.Max(Mathf.Abs(direction.x), .01f), reachY / Mathf.Max(Mathf.Abs(direction.y), .01f));
                    ((RectTransform)transform).anchoredPosition = direction * Mathf.Min(1, fit);
                    pointer.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                }
            }
            frame.color = arrow.color = info.accent;
            portrait.sprite = info.portrait;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1 : 0, Time.unscaledDeltaTime * 5f);
        }
    }
}
