using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class Nivel1SprintButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private static Nivel1SprintButton active;
    private PlayerMovement movement;
    private RectTransform rect;
    private int? pointer;
    public bool Held => pointer.HasValue;

    public void Initialize(PlayerMovement owner, RectTransform area)
    {
        movement = owner;
        rect = area;
    }

    private void OnEnable() => active = this;

    public bool ContainsMouse() => rect && Mouse.current != null &&
        RectTransformUtility.RectangleContainsScreenPoint(rect, Mouse.current.position.ReadValue());

    public static bool ConsumesAttackClick() => active && active.ContainsMouse() &&
        Mouse.current.leftButton.wasPressedThisFrame &&
        !(Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || Held) return;
        pointer = e.pointerId;
        movement.HudSprintHeld = true;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer == e.pointerId) Release();
    }

    private void Release()
    {
        pointer = null;
        if (movement) movement.HudSprintHeld = false;
    }

    private void OnApplicationFocus(bool focused) { if (!focused) Release(); }

    private void OnDisable()
    {
        Release();
        if (active == this) active = null;
    }
}
