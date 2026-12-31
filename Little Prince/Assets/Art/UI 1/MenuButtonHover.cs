using UnityEngine;
using UnityEngine.EventSystems;

// Tracks whether a menu button is hovered by the pointer or selected by keyboard / gamepad navigation.
public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private bool pointerOver;
    private bool navSelected;

    public bool Hovered => pointerOver || navSelected;
    public bool PointerOver => pointerOver;

    public void ResetHover()
    {
        pointerOver = false;
        navSelected = false;
    }

    public void OnPointerEnter(PointerEventData eventData) => pointerOver = true;

    public void OnPointerExit(PointerEventData eventData) => pointerOver = false;

    // Mouse clicks also select the button; only count selection that came from navigation
    public void OnSelect(BaseEventData eventData) => navSelected = !(eventData is PointerEventData);

    public void OnDeselect(BaseEventData eventData) => navSelected = false;

    void OnDisable() => ResetHover();
}
