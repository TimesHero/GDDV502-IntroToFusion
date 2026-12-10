using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PlayerLocalInput : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;

    private PlayerNetworkInput bufferedInput;
    private bool resetButtons = false;

    private readonly Plane aimPlane =
        new (Vector3.forward, Vector3.zero);
    private readonly Rect statusRect = 
        new (0, 0, 400, 24); 

    void Update()
    {
        if (resetButtons)
        {
            bufferedInput.Buttons = default;
            resetButtons = false;
        }
        Keyboard kbd = Keyboard.current;
        if (!Application.isFocused || kbd == null)
        {
            bufferedInput = default;
            return;
        }
        float moveX = 0f;

        if (kbd.aKey.isPressed || kbd.leftArrowKey.isPressed)
            moveX = -1f;

        if (kbd.dKey.isPressed || kbd.rightArrowKey.isPressed)
            moveX = 1f;

        bufferedInput.MoveX = moveX;

        if(kbd.spaceKey.isPressed)
            bufferedInput.Buttons.Set(PlayerAction.Jump, true);

        if(kbd.rKey.isPressed)
            bufferedInput.Buttons.Set(PlayerAction.Reload, true);

        ReadMouse();

    }

    private void ReadMouse()
    {
        bufferedInput.AimValid = false;
        Mouse mouse = Mouse.current;

        if (mouse == null || aimCamera == null)
        {
            bufferedInput.Buttons.Set(PlayerAction.Shoot, false);
            return;
        }

        Vector2 screenPos = mouse.position.ReadValue();
        Vector2 screenRect = new (screenPos.x, Screen.height - screenPos.y);

        // The cursor is outside the game view or over the status bar, so a click here isn't a shot.
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool blockShot = !aimCamera.pixelRect.Contains(screenPos) || statusRect.Contains(screenRect) || overUI;
        if (blockShot)
        {
            bufferedInput.Buttons.Set(PlayerAction.Shoot, false);
        }

        Ray mouseRay = aimCamera.ScreenPointToRay(screenPos);

        if(!aimPlane.Raycast(mouseRay, out float distance))
        {
            bufferedInput.Buttons.Set(PlayerAction.Shoot, false);
            return;
        }

        bufferedInput.AimValid = true;
        bufferedInput.AimWorldPosition = mouseRay.GetPoint(distance);

        if(mouse.leftButton.isPressed && !blockShot)
        {
            bufferedInput.Buttons.Set(PlayerAction.Shoot, true);
        }
    }

    public PlayerNetworkInput ReadInput()
    {
        resetButtons = true;
        return Application.isFocused ? bufferedInput : default;
    }
}
