
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class JumperCursorFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Default Cursor")]
    [SerializeField] private Texture2D defaultCursor;
    [SerializeField] private Vector2 defaultHotspot = Vector2.zero;

    [Header("Interaction Cursor")]
    [SerializeField] private Texture2D interactionCursor;
    [SerializeField] private Vector2 interactionHotspot = Vector2.zero;

    [Header("Cursor Settings")]
    [SerializeField] private CursorMode cursorMode = CursorMode.Auto;

    private bool isHovered;
    private bool interactionCursorActive;

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateCursor();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        RestoreDefaultCursor();
    }

    private void Update()
    {
        UpdateCursor();
    }

    private void UpdateCursor()
    {
        bool canInteract =
            isHovered &&
            !ScenePixelTransition.InputLocked &&
            EventSystem.current != null &&
            EventSystem.current.isActiveAndEnabled;

        if (canInteract && !interactionCursorActive)
        {
            if (interactionCursor == null) return;

            Cursor.SetCursor(
                interactionCursor,
                interactionHotspot,
                cursorMode
            );

            interactionCursorActive = true;
        }
        else if (!canInteract && interactionCursorActive)
        {
            RestoreDefaultCursor();
        }
    }

    private void RestoreDefaultCursor()
    {
        if (!interactionCursorActive) return;

        Cursor.SetCursor(
            defaultCursor,
            defaultCursor != null
                ? defaultHotspot
                : Vector2.zero,
            cursorMode
        );

        interactionCursorActive = false;
    }

    private void OnDisable()
    {
        isHovered = false;
        RestoreDefaultCursor();
    }

    private void OnDestroy()
    {
        RestoreDefaultCursor();
    }
}
