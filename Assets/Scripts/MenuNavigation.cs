
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class MenuNavigation : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField] private Selectable firstSelectedButton;

    [Header("Input Detection")]
    [SerializeField] private InputActionReference pauseAction;

    [SerializeField, Range(0.1f, 1f)]
    private float navigationThreshold = 0.5f;

    private bool selectionPending;

    private static readonly List<MenuNavigation> activeMenus =
        new List<MenuNavigation>();

    private static bool wasDirectionHeld;

    public static bool UsingGamepad { get; private set; }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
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
        {
            activeMenus.Add(this);
        }

        InputSystemUIInputModule uiModule = GetUIInputModule();

        if (MouseWasUsed())
        {
            UsingGamepad = false;
        }
        else if (PauseWasPressed(uiModule))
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

        if (!UsingGamepad)
        {
            selectionPending = true;

            if (currentSelection != null)
            {
                eventSystem.SetSelectedGameObject(null);
            }

            return;
        }

        if (firstSelectedButton == null ||
            !firstSelectedButton.isActiveAndEnabled ||
            !firstSelectedButton.IsInteractable())
            return;

        Selectable currentButton =
            currentSelection != null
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

        if (eventSystem.currentSelectedGameObject != null)
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }

    private void UpdateInputMode()
    {
        InputSystemUIInputModule uiModule = GetUIInputModule();

        bool directionHeld = false;
        bool navigationUsed = false;

        if (uiModule != null && uiModule.isActiveAndEnabled)
        {
            InputAction moveAction =
                uiModule.move != null
                    ? uiModule.move.action
                    : null;

            if (moveAction != null && moveAction.enabled)
            {
                Vector2 navigationInput =
                    moveAction.ReadValue<Vector2>();

                directionHeld =
                    navigationInput.sqrMagnitude >
                    navigationThreshold * navigationThreshold;

                navigationUsed =
                    directionHeld &&
                    (!wasDirectionHeld ||
                     moveAction.WasPerformedThisFrame());
            }

            navigationUsed =
                navigationUsed ||
                ActionWasPressed(uiModule.submit) ||
                ActionWasPressed(uiModule.cancel);
        }

        navigationUsed =
            navigationUsed || PauseWasPressed(uiModule);

        wasDirectionHeld = directionHeld;

        if (MouseWasUsed())
        {
            UsingGamepad = false;
        }
        else if (navigationUsed)
        {
            UsingGamepad = true;
        }
    }

    private bool PauseWasPressed(
        InputSystemUIInputModule uiModule
    )
    {
        if (ActionWasPressed(pauseAction))
        {
            return true;
        }

        if (uiModule == null ||
            uiModule.actionsAsset == null)
            return false;

        InputAction action =
            uiModule.actionsAsset.FindAction(
                "Pause",
                false
            );

        return action != null &&
               action.enabled &&
               action.WasPressedThisFrame();
    }

    private static bool ActionWasPressed(
        InputActionReference actionReference
    )
    {
        return actionReference != null &&
               actionReference.action != null &&
               actionReference.action.enabled &&
               actionReference.action.WasPressedThisFrame();
    }

    private static InputSystemUIInputModule GetUIInputModule()
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null)
        {
            return null;
        }

        return eventSystem.GetComponent<InputSystemUIInputModule>();
    }

    private static bool MouseWasUsed()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            return false;
        }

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
