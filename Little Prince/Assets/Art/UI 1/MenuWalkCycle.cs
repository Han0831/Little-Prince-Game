using UnityEngine;
using UnityEngine.UI;

// Port of PlayCanvas menuWalkCycle.js: flips through the 8 walk frames on a UI Image.
[RequireComponent(typeof(Image))]
public class MenuWalkCycle : MonoBehaviour
{
    // Two steps per cycle at the original prince cadence (1.6 steps/second).
    [SerializeField] private float framesPerSecond = 6.4f;
    [SerializeField] private Sprite[] frames;

    private Image image;
    private float elapsed;
    private int frameIndex = -1;

    void Awake()
    {
        image = GetComponent<Image>();
        ShowFrame(0);
    }

    private void ShowFrame(int index)
    {
        if (frameIndex == index || frames == null || frames.Length == 0)
            return;

        frameIndex = index;
        image.sprite = frames[index];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0)
            return;

        float fps = Mathf.Max(0f, framesPerSecond);
        elapsed = (elapsed + Time.deltaTime * fps) % frames.Length;
        ShowFrame(Mathf.FloorToInt(elapsed));
    }
}
