
using UnityEngine;
using UnityEngine.InputSystem;

public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    [Header("Movement")]
    [SerializeField] private InputActionReference moveHorizontalAction;
    [SerializeField] private InputActionReference climbVerticalAction;

    [Header("Actions")]
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference attackAction;
    [SerializeField] private InputActionReference grappleAction;
    [SerializeField] private InputActionReference pauseAction;

    private bool isMainInstance;
    private bool hazardInputLocked;

    // Pause input protection.
    private int gameplayBlockedFrame = -1;

    public void SetHazardInputLocked(bool locked)
    {
        hazardInputLocked = locked;
    }

    // Blocks gameplay inputs during the current frame.
    // Used when closing a menu to avoid accidental actions.
    public void BlockGameplayInputForCurrentFrame()
    {
        gameplayBlockedFrame = Time.frameCount;
    }

    // Existing system locks.
    private bool SystemInputLocked =>
        hazardInputLocked ||
        ScenePixelTransition.InputLocked ||
        LevelStartGate.InputLocked;

    // Gameplay inputs are also blocked during pause.
    private bool InputLocked =>
        SystemInputLocked ||
        Time.timeScale <= 0f ||
        gameplayBlockedFrame == Time.frameCount;

    public float MoveHorizontal
    {
        get
        {
            if (InputLocked || moveHorizontalAction == null) return 0f;
            return moveHorizontalAction.action.ReadValue<float>();
        }
    }

    public float ClimbVertical
    {
        get
        {
            if (InputLocked || climbVerticalAction == null) return 0f;
            return climbVerticalAction.action.ReadValue<float>();
        }
    }

    public Vector2 GrappleDirection => new Vector2(MoveHorizontal, ClimbVertical);

    public bool JumpPressedThisFrame => !InputLocked && jumpAction != null && jumpAction.action.WasPressedThisFrame();
    public bool JumpReleasedThisFrame => !InputLocked && jumpAction != null && jumpAction.action.WasReleasedThisFrame();
    public bool JumpHeld => !InputLocked && jumpAction != null && jumpAction.action.IsPressed();

    public bool AttackPressedThisFrame => !InputLocked && attackAction != null && attackAction.action.WasPressedThisFrame();
    public bool AttackHeld => !InputLocked && attackAction != null && attackAction.action.IsPressed();

    public bool GrapplePressedThisFrame => !InputLocked && grappleAction != null && grappleAction.action.WasPressedThisFrame();
    public bool GrappleHeld => !InputLocked && grappleAction != null && grappleAction.action.IsPressed();
    public bool GrappleReleasedThisFrame => !InputLocked && grappleAction != null && grappleAction.action.WasReleasedThisFrame();

    // Pause must remain available when Time.timeScale is zero.
    public bool PausePressedThisFrame => !SystemInputLocked && pauseAction != null && pauseAction.action.WasPressedThisFrame();

    // Raw input detection for the level start screen.
    // These methods intentionally ignore gameplay input locks.

    public bool HasGameplayInputHeld()
    {
        return
            HasAxisInput(moveHorizontalAction) ||
            HasAxisInput(climbVerticalAction) ||
            IsActionHeld(jumpAction) ||
            IsActionHeld(attackAction) ||
            IsActionHeld(grappleAction) ||
            IsActionHeld(pauseAction);
    }

    public bool HasGameplayInputPressedThisFrame()
    {
        return
            WasActionPressed(moveHorizontalAction) ||
            WasActionPressed(climbVerticalAction) ||
            WasActionPressed(jumpAction) ||
            WasActionPressed(attackAction) ||
            WasActionPressed(grappleAction) ||
            WasActionPressed(pauseAction);
    }

    private bool HasAxisInput(InputActionReference actionReference)
    {
        return actionReference != null &&
            actionReference.action != null &&
            Mathf.Abs(actionReference.action.ReadValue<float>()) > 0.2f;
    }

    private bool IsActionHeld(InputActionReference actionReference)
    {
        return actionReference != null &&
            actionReference.action != null &&
            actionReference.action.IsPressed();
    }

    private bool WasActionPressed(InputActionReference actionReference)
    {
        return actionReference != null &&
            actionReference.action != null &&
            actionReference.action.WasPressedThisFrame();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        isMainInstance = true;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        if (!isMainInstance) return;
        EnableAllActions();
    }

    private void Start()
    {
        if (isMainInstance) EnableAllActions();
    }

    private void OnDisable()
    {
        if (!isMainInstance) return;
        DisableAllActions();
    }

    private void EnableAllActions()
    {
        EnableAction(moveHorizontalAction);
        EnableAction(climbVerticalAction);
        EnableAction(jumpAction);
        EnableAction(attackAction);
        EnableAction(grappleAction);
        EnableAction(pauseAction);
    }

    private void EnableAction(InputActionReference actionReference)
    {
        if (actionReference != null) actionReference.action.Enable();
    }

    private void DisableAllActions()
    {
        DisableAction(moveHorizontalAction);
        DisableAction(climbVerticalAction);
        DisableAction(jumpAction);
        DisableAction(attackAction);
        DisableAction(grappleAction);
        DisableAction(pauseAction);
    }

    private void DisableAction(InputActionReference actionReference)
    {
        if (actionReference != null) actionReference.action.Disable();
    }
}
