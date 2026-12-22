using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(WorldSpaceParallax))]
[DefaultExecutionOrder(10001)]
public class ReverseParallax : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Utiliser la meme camera que WorldSpaceParallax. Si vide, utilise Camera.main.")]
    [SerializeField] private Camera targetCamera;

    private WorldSpaceParallax parallax;
    private Vector3 originalWorldPosition;
    private Vector2 referenceCameraPosition;
    private bool referenceInitialized;

    [Tooltip("Utiliser la meme reference que WorldSpaceParallax, ou laisser vide dans les deux scripts.")]
    [SerializeField] private Transform cameraReference;

    private void Awake()
    {
        parallax = GetComponent<WorldSpaceParallax>();
        originalWorldPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (parallax == null || !parallax.isActiveAndEnabled)
            return;

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
            return;

        Vector2 cameraPosition = targetCamera.transform.position;
        if (!referenceInitialized)
        {
            referenceCameraPosition = cameraReference != null
                ? (Vector2)cameraReference.position
                : cameraPosition;
            referenceInitialized = true;
        }

        Vector2 cameraDelta = cameraPosition - referenceCameraPosition;
        Vector3 basePosition = transform.position;
        Vector2 baseOffset = (Vector2)(basePosition - originalWorldPosition);

        // Inverse le deplacement relatif a la camera, sans accumulation.
        Vector2 reversedOffset = 2f * cameraDelta - baseOffset;
        transform.position = new Vector3(
            originalWorldPosition.x + reversedOffset.x,
            originalWorldPosition.y + reversedOffset.y,
            basePosition.z);
    }
}
