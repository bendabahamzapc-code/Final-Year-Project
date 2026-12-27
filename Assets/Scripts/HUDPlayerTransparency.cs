
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
[DefaultExecutionOrder(1000)]
public class HUDPlayerTransparency : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Collider2D playerCollider;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private RectTransform detectionArea;

    [Header("Transparency Settings")]
    [SerializeField, Range(0f, 1f)]
    private float normalAlpha = 1f;

    [SerializeField, Range(0f, 1f)]
    private float overlapAlpha = 0.25f;

    [Header("Timing")]
    [SerializeField, Min(0f)]
    private float restoreDelay = 0.5f;

    [SerializeField, Min(0f)]
    private float fadeDuration = 0.15f;

    [Header("Detection Settings")]
    [SerializeField, Min(0f)]
    private float detectionPadding = 5f;

    [SerializeField]
    private bool detectChildGraphics = true;

    [Header("Debug")]
    [SerializeField] private bool playerBehindUI;
    [SerializeField] private int detectedGraphicsCount;
    [SerializeField] private float currentAlpha;
    [SerializeField] private float restoreTimer;

    private CanvasGroup canvasGroup;
    private Canvas parentCanvas;

    private readonly Vector3[] uiCorners = new Vector3[4];

    private readonly List<Graphic> uiGraphics =
        new List<Graphic>();

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (detectionArea == null)
        {
            detectionArea = GetComponent<RectTransform>();
        }

        if (detectionArea != null)
        {
            parentCanvas =
                detectionArea.GetComponentInParent<Canvas>();
        }

        canvasGroup.alpha = normalAlpha;
        currentAlpha = normalAlpha;
    }

    private void Start()
    {
        FindReferences();
    }

    private void FindReferences()
    {
        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        if (playerCollider == null)
        {
            PlayerHealth player =
                FindFirstObjectByType<PlayerHealth>();

            if (player != null)
            {
                Collider2D[] colliders =
                    player.GetComponentsInChildren<Collider2D>();

                Rigidbody2D playerRb =
                    player.GetComponent<Rigidbody2D>();

                foreach (Collider2D col in colliders)
                {
                    if (!col.isTrigger &&
                        col.attachedRigidbody == playerRb)
                    {
                        playerCollider = col;
                        break;
                    }
                }
            }
        }
    }

    private void LateUpdate()
    {
        
        if (Time.timeScale <= 0f)
            return;

        if (playerCollider == null ||
            gameplayCamera == null)
        {
            FindReferences();
        }

        if (playerCollider == null ||
            gameplayCamera == null ||
            detectionArea == null ||
            parentCanvas == null)
        {
            return;
        }

        playerBehindUI = IsPlayerBehindUI();

        if (playerBehindUI)
        {
            restoreTimer = restoreDelay;
        }
        else
        {
            restoreTimer = Mathf.Max(
                0f,
                restoreTimer - Time.deltaTime
            );
        }

        float transparentAlpha =
            Mathf.Min(overlapAlpha, normalAlpha);

        float targetAlpha =
            playerBehindUI || restoreTimer > 0f
            ? transparentAlpha
            : normalAlpha;

        if (fadeDuration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
        }
        else
        {
            float alphaDifference =
                Mathf.Abs(normalAlpha - transparentAlpha);

            float fadeSpeed =
                alphaDifference / fadeDuration;

            canvasGroup.alpha = Mathf.MoveTowards(
                canvasGroup.alpha,
                targetAlpha,
                fadeSpeed * Time.deltaTime
            );
        }

        currentAlpha = canvasGroup.alpha;
    }

    private bool IsPlayerBehindUI()
    {
        detectedGraphicsCount = 0;

        if (!playerCollider.isActiveAndEnabled)
            return false;

        Bounds playerBounds = playerCollider.bounds;

        float z = playerBounds.center.z;

        Vector3 bottomLeft =
            gameplayCamera.WorldToScreenPoint(
                new Vector3(
                    playerBounds.min.x,
                    playerBounds.min.y,
                    z
                )
            );

        Vector3 topRight =
            gameplayCamera.WorldToScreenPoint(
                new Vector3(
                    playerBounds.max.x,
                    playerBounds.max.y,
                    z
                )
            );

        Vector3 topLeft =
            gameplayCamera.WorldToScreenPoint(
                new Vector3(
                    playerBounds.min.x,
                    playerBounds.max.y,
                    z
                )
            );

        Vector3 bottomRight =
            gameplayCamera.WorldToScreenPoint(
                new Vector3(
                    playerBounds.max.x,
                    playerBounds.min.y,
                    z
                )
            );

        if (bottomLeft.z <= 0f ||
            topRight.z <= 0f ||
            topLeft.z <= 0f ||
            bottomRight.z <= 0f)
        {
            return false;
        }

        Rect playerRect = Rect.MinMaxRect(
            Mathf.Min(
                Mathf.Min(bottomLeft.x, topRight.x),
                Mathf.Min(topLeft.x, bottomRight.x)
            ) - detectionPadding,

            Mathf.Min(
                Mathf.Min(bottomLeft.y, topRight.y),
                Mathf.Min(topLeft.y, bottomRight.y)
            ) - detectionPadding,

            Mathf.Max(
                Mathf.Max(bottomLeft.x, topRight.x),
                Mathf.Max(topLeft.x, bottomRight.x)
            ) + detectionPadding,

            Mathf.Max(
                Mathf.Max(bottomLeft.y, topRight.y),
                Mathf.Max(topLeft.y, bottomRight.y)
            ) + detectionPadding
        );

        // Detecte directement les elements UI enfants,
        // y compris les PV generes dynamiquement.
        if (detectChildGraphics)
        {
            uiGraphics.Clear();

            detectionArea.GetComponentsInChildren<Graphic>(
                false,
                uiGraphics
            );

            bool overlapDetected = false;

            foreach (Graphic graphic in uiGraphics)
            {
                if (graphic == null ||
                    !graphic.isActiveAndEnabled)
                {
                    continue;
                }

                detectedGraphicsCount++;

                Rect uiRect = GetUIScreenRect(
                    graphic.rectTransform
                );

                if (playerRect.Overlaps(uiRect))
                {
                    overlapDetected = true;
                }
            }

            if (detectedGraphicsCount > 0)
            {
                return overlapDetected;
            }
        }

        // Detection classique si aucun Graphic
        // n'est disponible dans le container.
        Rect containerRect =
            GetUIScreenRect(detectionArea);

        return playerRect.Overlaps(containerRect);
    }

    private Rect GetUIScreenRect(RectTransform rectTransform)
    {
        rectTransform.GetWorldCorners(uiCorners);

        Canvas graphicCanvas =
            rectTransform.GetComponentInParent<Canvas>();

        Canvas rootCanvas =
            graphicCanvas != null
            ? graphicCanvas.rootCanvas
            : parentCanvas.rootCanvas;

        Camera uiCamera = null;

        if (rootCanvas.renderMode !=
            RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = rootCanvas.worldCamera;

            if (uiCamera == null)
            {
                uiCamera = gameplayCamera;
            }
        }

        Vector2 firstCorner =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                uiCorners[0]
            );

        Vector2 min = firstCorner;
        Vector2 max = firstCorner;

        for (int i = 1; i < uiCorners.Length; i++)
        {
            Vector2 screenPoint =
                RectTransformUtility.WorldToScreenPoint(
                    uiCamera,
                    uiCorners[i]
                );

            min = Vector2.Min(min, screenPoint);
            max = Vector2.Max(max, screenPoint);
        }

        return Rect.MinMaxRect(
            min.x,
            min.y,
            max.x,
            max.y
        );
    }

    private void OnDisable()
    {
        restoreTimer = 0f;
        playerBehindUI = false;
        detectedGraphicsCount = 0;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = normalAlpha;
            currentAlpha = normalAlpha;
        }
    }
}
