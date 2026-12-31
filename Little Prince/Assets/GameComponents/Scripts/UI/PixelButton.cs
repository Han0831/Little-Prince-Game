using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LittlePrince.UI
{
    // Menu button look: dark key cap normally, gold cap with dark text while selected.
    // Hovering selects too, so mouse and keyboard/gamepad share one highlight.
    [RequireComponent(typeof(Button))]
    public class PixelButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        public Image cap;
        public TextMeshProUGUI label;
        public Sprite normalSprite, selectedSprite;
        public Color normalText, selectedText, selectedTint = Color.white;

        public void OnSelect(BaseEventData data) { Show(true); }
        public void OnDeselect(BaseEventData data) { Show(false); }
        public void OnPointerEnter(PointerEventData data)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }
        void OnEnable()
        {
            Show(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
        }
        void Show(bool selected)
        {
            cap.sprite = selected ? selectedSprite : normalSprite;
            cap.color = selected ? selectedTint : Color.white;
            label.color = selected ? selectedText : normalText;
        }
    }
}
