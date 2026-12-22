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

    public void SetHazardInputLocked(bool locked)
    {
        hazardInputLocked = locked;
    }

    public float MoveHorizontal
    {
        get
        {
            if (hazardInputLocked || moveHorizontalAction == null) return 0f;
            return moveHorizontalAction.action.ReadValue<float>();
        }
    }

    public float ClimbVertical
    {
        get
        {
            if (hazardInputLocked || climbVerticalAction == null) return 0f;
            return climbVerticalAction.action.ReadValue<float>();
        }
    }

    public Vector2 GrappleDirection => new Vector2(MoveHorizontal, ClimbVertical);

    public bool JumpPressedThisFrame => !hazardInputLocked && jumpAction != null && jumpAction.action.WasPressedThisFrame();
    public bool JumpReleasedThisFrame => !hazardInputLocked && jumpAction != null && jumpAction.action.WasReleasedThisFrame();
    public bool JumpHeld => !hazardInputLocked && jumpAction != null && jumpAction.action.IsPressed();
    public bool AttackPressedThisFrame => !hazardInputLocked && attackAction != null && attackAction.action.WasPressedThisFrame();
    public bool AttackHeld => !hazardInputLocked && attackAction != null && attackAction.action.IsPressed();
    public bool GrapplePressedThisFrame => !hazardInputLocked && grappleAction != null && grappleAction.action.WasPressedThisFrame();
    public bool GrappleHeld => !hazardInputLocked && grappleAction != null && grappleAction.action.IsPressed();
    public bool GrappleReleasedThisFrame => !hazardInputLocked && grappleAction != null && grappleAction.action.WasReleasedThisFrame();
    public bool PausePressedThisFrame => !hazardInputLocked && pauseAction != null && pauseAction.action.WasPressedThisFrame();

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
