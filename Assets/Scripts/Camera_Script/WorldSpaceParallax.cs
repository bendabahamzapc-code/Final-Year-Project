using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public class WorldSpaceParallax : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera du jeu. Si vide, utilise Camera.main.")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Position mondiale de la camera pour laquelle le decor conserve son placement dans la Scene. Si vide, utilise la position de la camera au premier LateUpdate.")]
    [SerializeField] private Transform cameraReference;

    [Header("Parallax")]
    [Tooltip("0 = fixe dans le monde. Plus la valeur est grande, plus le decor semble lointain. Le suivi integral de la camera est volontairement exclu.")]
    [SerializeField, Range(0f, 0.95f)] private float horizontalStrength = 0.4f;
    [SerializeField, Range(0f, 0.95f)] private float verticalStrength = 0.15f;

    private Vector3 originalWorldPosition;
    private Vector2 referenceCameraPosition;
    private bool referenceInitialized;

    private void Awake()
    {
        originalWorldPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
            return;

        Vector3 cameraPosition = targetCamera.transform.position;

        if (!referenceInitialized)
        {
            referenceCameraPosition = cameraReference != null
                ? (Vector2)cameraReference.position
                : (Vector2)cameraPosition;
            referenceInitialized = true;
        }

        Vector2 cameraDelta = (Vector2)cameraPosition - referenceCameraPosition;
        float x = cameraDelta.x * Mathf.Clamp(horizontalStrength, 0f, 0.95f);
        float y = cameraDelta.y * Mathf.Clamp(verticalStrength, 0f, 0.95f);

        // Absolute offset from the authored position, never accumulated.
        // Keep the original Z position and do not move the camera.
        transform.position = originalWorldPosition + new Vector3(x, y, 0f);
    }
}
