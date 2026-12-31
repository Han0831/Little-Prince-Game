using UnityEngine;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // One diamond per checkpoint: saved ones are gold, the next one breathes, and a newly saved one pops.
    public class ProgressPips : MonoBehaviour
    {
        public Image[] pips;
        public Sprite reachedSprite, aheadSprite;
        public Color aheadTint = Color.white;
        int reached = -1, total;
        float pop;

        public void Set(int index, int count)
        {
            if (reached >= 0 && index > reached) pop = 1;
            reached = index;
            total = Mathf.Min(count, pips.Length);
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < total);
                pips[i].sprite = i <= reached ? reachedSprite : aheadSprite;
                pips[i].color = i <= reached ? Color.white : aheadTint;
            }
        }

        // Unscaled time so the copy in the pause menu keeps animating while the game is frozen.
        void Update()
        {
            if (total == 0) return;
            pop = Mathf.MoveTowards(pop, 0, Time.unscaledDeltaTime * 1.5f);
            if (reached >= 0) pips[reached].transform.localScale = Vector3.one * (1 + pop * .6f);
            if (reached + 1 < total)
            {
                var tint = aheadTint;
                tint.a *= Mathf.Lerp(.45f, 1f, (Mathf.Sin(Time.unscaledTime * 4f) + 1) * .5f);
                pips[reached + 1].color = tint;
            }
        }
    }
}
