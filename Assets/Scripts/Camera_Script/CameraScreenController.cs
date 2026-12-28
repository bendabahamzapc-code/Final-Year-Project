
using UnityEngine;

public class CameraScreenController : MonoBehaviour
{
    public enum CameraMode
    {
        ScreenBased,
        HorizontalFollow,
        Frozen
    }

    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Camera Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private bool instantMove = false;

    [Header("Horizontal Follow")]
    [SerializeField] private float followSmoothSpeed = 8f;
    [SerializeField] private float horizontalOffset = 0f;
    [SerializeField] private float minFollowX = -10f;
    [SerializeField] private float maxFollowX = 10f;
    [SerializeField] private float leftDeadZone = 2f;
    [SerializeField] private float rightDeadZone = 2f;

    [Header("Slow Motion During Screen Transition")]
    [SerializeField] private bool slowMotionDuringTransition = true;
    [SerializeField] private float transitionTimeScale = 0.1f;

    [Header("Damage Camera Shake")]
    [SerializeField] private bool enableDamageShake = true;

    [SerializeField, Min(0f)]
    private float shakeDuration = 0.15f;

    [SerializeField, Min(0f)]
    private float shakeIntensityX = 0.12f;

    [SerializeField, Min(0f)]
    private float shakeIntensityY = 0.08f;

    [SerializeField, Min(0.1f)]
    private float shakeFrequency = 25f;

    [SerializeField]
    private bool smoothFadeOut = true;

    private bool isShaking;
    private float shakeStartTime;
    private float shakeSeed;
    private Vector3 currentShakeOffset;

    private CameraMode currentMode = CameraMode.ScreenBased;

    private Vector3 targetPosition;
    private bool isMovingToScreenTarget;

    private float fixedY;
    private float fixedZ;

    // =====================================================
    // SCREEN TRANSITION INFORMATION
    // =====================================================

    public bool IsScreenTransitioning =>
        isMovingToScreenTarget;

    public event System.Action OnScreenTransitionEnded;

    private void Start()
    {
        targetPosition = transform.position;

        fixedY = transform.position.y;
        fixedZ = transform.position.z;

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }
    }

    private void LateUpdate()
    {
        // Retire le decalage de la frame precedente
        // avant de calculer le mouvement normal.
        RemoveShakeOffset();

        if (currentMode == CameraMode.HorizontalFollow)
        {
            FollowPlayerHorizontally();
        }
        else if (currentMode == CameraMode.ScreenBased)
        {
            MoveToScreenTarget();
        }

        // Le shake fonctionne dans les trois modes,
        // y compris lorsque la camera est Frozen.
        UpdateDamageShake();
    }

    private void MoveToScreenTarget()
    {
        if (!isMovingToScreenTarget) return;

        if (instantMove)
        {
            transform.position = targetPosition;
            StopScreenTransition();
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.unscaledDeltaTime
        );

        if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
        {
            transform.position = targetPosition;
            StopScreenTransition();
        }
    }

    private void FollowPlayerHorizontally()
    {
        if (player == null) return;

        float cameraX = transform.position.x;
        float playerX = player.position.x + horizontalOffset;

        float leftLimit = cameraX - leftDeadZone;
        float rightLimit = cameraX + rightDeadZone;

        float targetX = cameraX;

        if (playerX < leftLimit)
        {
            targetX = playerX + leftDeadZone;
        }
        else if (playerX > rightLimit)
        {
            targetX = playerX - rightDeadZone;
        }

        targetX = Mathf.Clamp(targetX, minFollowX, maxFollowX);

        Vector3 desiredPosition = new Vector3(
            targetX,
            fixedY,
            fixedZ
        );

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmoothSpeed * Time.deltaTime
        );
    }

    public void MoveCameraTo(Transform newTarget)
    {
        RemoveShakeOffset();

        currentMode = CameraMode.ScreenBased;

        fixedY = newTarget.position.y;
        fixedZ = transform.position.z;

        targetPosition = new Vector3(
            newTarget.position.x,
            newTarget.position.y,
            transform.position.z
        );

        StartScreenTransition();
    }

    public void StartHorizontalFollow(float minX, float maxX)
    {
        RemoveShakeOffset();

        currentMode = CameraMode.HorizontalFollow;

        minFollowX = minX;
        maxFollowX = maxX;

        fixedY = transform.position.y;
        fixedZ = transform.position.z;

        StopScreenTransition();
    }

    public void StartHorizontalFollow(float minX, float maxX, float newFixedY)
    {
        RemoveShakeOffset();

        currentMode = CameraMode.HorizontalFollow;

        minFollowX = minX;
        maxFollowX = maxX;

        fixedY = newFixedY;
        fixedZ = transform.position.z;

        StopScreenTransition();
    }

    public void FreezeCamera()
    {
        currentMode = CameraMode.Frozen;

        StopScreenTransition();
    }

    public void ReturnToScreenBased()
    {
        currentMode = CameraMode.ScreenBased;
    }

    private void StartScreenTransition()
    {
        isMovingToScreenTarget = true;

        // Ne remplace pas une pause deja active
        // par le slow motion de la camera.
        if (slowMotionDuringTransition &&
            Time.timeScale > 0f)
        {
            Time.timeScale = transitionTimeScale;
        }
    }

    private void StopScreenTransition()
    {
        bool wasTransitioning =
            isMovingToScreenTarget;

        isMovingToScreenTarget = false;

        if (slowMotionDuringTransition)
        {
            // Ne relance pas le temps si le jeu
            // est deja fige par un autre systeme.
            if (Time.timeScale > 0f ||
                (wasTransitioning && transitionTimeScale <= 0f))
            {
                Time.timeScale = 1f;
            }
        }

        // Previent le menu Pause uniquement
        // apres la fin de la transition.
        if (wasTransitioning)
        {
            OnScreenTransitionEnded?.Invoke();
        }
    }

    // =====================================================
    // DAMAGE CAMERA SHAKE
    // =====================================================

    public void PlayDamageShake()
    {
        if (!isActiveAndEnabled ||
            !enableDamageShake ||
            shakeDuration <= 0f)
        {
            return;
        }

        RemoveShakeOffset();

        isShaking = true;
        shakeStartTime = Time.unscaledTime;

        shakeSeed = Random.Range(0f, 1000f);
    }

    private void UpdateDamageShake()
    {
        if (!isShaking)
        {
            return;
        }

        if (!enableDamageShake || shakeDuration <= 0f)
        {
            StopDamageShake();
            return;
        }

        float elapsed =
            Time.unscaledTime - shakeStartTime;

        if (elapsed >= shakeDuration)
        {
            StopDamageShake();
            return;
        }

        float progress =
            Mathf.Clamp01(elapsed / shakeDuration);

        float intensityMultiplier =
            smoothFadeOut ? 1f - progress : 1f;

        float noiseTime =
            elapsed * shakeFrequency;

        float shakeX =
            (Mathf.PerlinNoise(
                shakeSeed,
                noiseTime
            ) * 2f - 1f)
            * shakeIntensityX
            * intensityMultiplier;

        float shakeY =
            (Mathf.PerlinNoise(
                noiseTime,
                shakeSeed + 100f
            ) * 2f - 1f)
            * shakeIntensityY
            * intensityMultiplier;

        currentShakeOffset = new Vector3(
            shakeX,
            shakeY,
            0f
        );

        transform.position += currentShakeOffset;
    }

    private void RemoveShakeOffset()
    {
        transform.position -= currentShakeOffset;

        currentShakeOffset = Vector3.zero;
    }

    public void StopDamageShake()
    {
        RemoveShakeOffset();

        isShaking = false;
        shakeStartTime = 0f;
    }

    // =====================================================
    // HAZARD RESPAWN
    // =====================================================

    public void SnapAfterHazardRespawn(Transform point)
    {
        // Aucun shake pendant la teleportation.
        StopDamageShake();

        if (point != null)
        {
            transform.position = new Vector3(
                point.position.x,
                point.position.y,
                transform.position.z
            );
        }

        targetPosition = transform.position;
        fixedY = transform.position.y;
        fixedZ = transform.position.z;

        StopScreenTransition();
    }

    // Restore a checkpoint's screen immediately, before the first frame.
    public void SnapToCheckpoint(Vector2 point)
    {
        StopDamageShake();

        currentMode = CameraMode.ScreenBased;
        transform.position = new Vector3(
            point.x,
            point.y,
            transform.position.z
        );
        targetPosition = transform.position;
        fixedY = transform.position.y;
        fixedZ = transform.position.z;
        isMovingToScreenTarget = false;
        // Do not alter Time.timeScale during scene initialization.
    }

    private void OnDisable()
    {
        StopDamageShake();

        bool wasTransitioning =
            isMovingToScreenTarget;

        isMovingToScreenTarget = false;

        // Evite de relancer le gameplay si
        // la camera est desactivee pendant une pause.
        if (Time.timeScale > 0f ||
            (wasTransitioning &&
             slowMotionDuringTransition &&
             transitionTimeScale <= 0f))
        {
            Time.timeScale = 1f;
        }
    }
}
