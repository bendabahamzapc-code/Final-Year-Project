
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class MenuNavigation : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private Selectable firstSelectedButton;

    private bool selectionPending;

    private static readonly List<MenuNavigation> activeMenus =
        new List<MenuNavigation>();

    private static bool wasDirectionHeld;

    public static bool UsingGamepad { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        activeMenus.Clear();
        UsingGamepad = false;
        wasDirectionHeld = false;
    }

    private void OnEnable()
    {
        selectionPending = true;

        if (!activeMenus.Contains(this))
            activeMenus.Add(this);

        Gamepad gamepad = Gamepad.current;

        // Detect opening the Pause Menu with the controller.
        if (gamepad != null &&
            gamepad.startButton.wasPressedThisFrame &&
            !MouseWasUsed())
        {
            UsingGamepad = true;
        }
    }

    private void OnDisable()
    {
        activeMenus.Remove(this);
    }

    private void Update()
    {
        if (GetActiveMenu() != this) return;

        if (ScenePixelTransition.InputLocked) return;
        if (LevelStartGate.InputLocked) return;

        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null ||
            !eventSystem.isActiveAndEnabled)
            return;

        UpdateInputMode();

        GameObject currentSelection =
            eventSystem.currentSelectedGameObject;

        // Mouse mode: no persistent button selection.
        if (!UsingGamepad)
        {
            selectionPending = true;

            if (currentSelection != null)
                eventSystem.SetSelectedGameObject(null);

            return;
        }

        if (firstSelectedButton == null ||
            !firstSelectedButton.isActiveAndEnabled ||
            !firstSelectedButton.IsInteractable())
            return;

        Selectable currentButton = currentSelection != null
            ? currentSelection.GetComponent<Selectable>()
            : null;

        if (selectionPending ||
            currentSelection == null ||
            !currentSelection.activeInHierarchy ||
            !currentSelection.transform.IsChildOf(transform) ||
            currentButton == null ||
            !currentButton.IsInteractable())
        {
            selectionPending = false;

            if (currentSelection != firstSelectedButton.gameObject)
            {
                eventSystem.SetSelectedGameObject(
                    firstSelectedButton.gameObject
                );
            }
        }
    }

    private void LateUpdate()
    {
        if (GetActiveMenu() != this) return;

        if (ScenePixelTransition.InputLocked) return;
        if (LevelStartGate.InputLocked) return;

        if (UsingGamepad) return;

        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null ||
            !eventSystem.isActiveAndEnabled)
            return;

        // Clear selections created by mouse clicks.
        if (eventSystem.currentSelectedGameObject != null)
            eventSystem.SetSelectedGameObject(null);
    }

    private void UpdateInputMode()
    {
        Gamepad gamepad = Gamepad.current;

        bool directionHeld = false;
        bool gamepadUsed = false;

        if (gamepad != null)
        {
            directionHeld =
                gamepad.leftStick.ReadValue().sqrMagnitude > 0.25f ||
                gamepad.dpad.ReadValue().sqrMagnitude > 0.25f;

            gamepadUsed =
                (directionHeld && !wasDirectionHeld) ||
                gamepad.dpad.up.wasPressedThisFrame ||
                gamepad.dpad.down.wasPressedThisFrame ||
                gamepad.dpad.left.wasPressedThisFrame ||
                gamepad.dpad.right.wasPressedThisFrame ||
                gamepad.buttonSouth.wasPressedThisFrame ||
                gamepad.buttonEast.wasPressedThisFrame ||
                gamepad.startButton.wasPressedThisFrame;
        }

        wasDirectionHeld = directionHeld;

        if (MouseWasUsed())
        {
            UsingGamepad = false;
        }
        else if (gamepadUsed)
        {
            UsingGamepad = true;
        }
    }

    private static bool MouseWasUsed()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null) return false;

        return
            mouse.delta.ReadValue().sqrMagnitude > 0.01f ||
            mouse.leftButton.wasPressedThisFrame ||
            mouse.rightButton.wasPressedThisFrame ||
            mouse.middleButton.wasPressedThisFrame ||
            mouse.scroll.ReadValue().sqrMagnitude > 0f;
    }

    private static MenuNavigation GetActiveMenu()
    {
        MenuNavigation result = null;

        for (int i = activeMenus.Count - 1; i >= 0; i--)
        {
            MenuNavigation menu = activeMenus[i];

            if (menu == null || !menu.isActiveAndEnabled)
                continue;

            if (result == null ||
                menu.transform.IsChildOf(result.transform))
            {
                result = menu;
            }
        }

        return result;
    }
}
