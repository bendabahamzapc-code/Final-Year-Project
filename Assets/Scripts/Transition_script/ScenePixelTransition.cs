
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-10000)]
public class ScenePixelTransition : MonoBehaviour
{
    [Header("Opening")]
    [SerializeField, Min(0.01f)] private float openingDuration = 1.2f;
    [SerializeField, Min(0f)] private float blackHoldDuration = 0f;
    [SerializeField, Range(1, 128)] private int openingSteps = 16;

    [Header("Closing")]
    [SerializeField, Min(0.01f)] private float closingDuration = 1.2f;
    [SerializeField, Range(1, 128)] private int closingSteps = 16;

    [Header("Pixel Edge")]
    [Tooltip("Number of square columns from the center to each side. Fewer columns = larger pixels.")]
    [SerializeField, Range(1, 128)] private int columnsPerSide = 16;
    [Tooltip("Maximum row delay, in pixel columns. Zero gives two straight edges.")]
    [SerializeField, Range(0, 16)] private int edgeVariation = 2;

    private static ScenePixelTransition instance;
    private Canvas overlay;
    private PixelCurtainGraphic curtain;
    private readonly List<EventSystem> disabledEventSystems = new List<EventSystem>();
    private bool locked;
    private bool firstFrame;
    private bool finishPending;
    private float elapsed;
    private int unlockedFrame = -1;

    private bool closing;
    private bool waitingForSceneLoad;
    private string pendingSceneName;

    public static bool InputLocked => instance != null &&
        (instance.locked || instance.unlockedFrame == Time.frameCount);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public static bool LoadSceneWithTransition(string sceneName)
    {
        if (InputLocked) return false;

        if (string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("ScenePixelTransition: invalid scene name: " + sceneName);
            return false;
        }

        if (instance == null || !instance.isActiveAndEnabled)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }

        instance.BeginClosing(sceneName);
        return true;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        CreateOverlay();
    }

    private void OnEnable()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        BeginOpening();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            BeginOpening();
    }

    private void CreateOverlay()
    {
        GameObject canvasObject = new GameObject("Pixel Transition Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        overlay = canvasObject.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 32767;

        GameObject graphicObject = new GameObject("Pixel Curtains", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(PixelCurtainGraphic));
        graphicObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = graphicObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        curtain = graphicObject.GetComponent<PixelCurtainGraphic>();
        curtain.color = Color.black;
        curtain.raycastTarget = true;
    }

    private void BeginOpening()
    {
        closing = false;
        waitingForSceneLoad = false;
        pendingSceneName = null;

        locked = true;
        firstFrame = true;
        finishPending = false;
        elapsed = 0f;
        overlay.gameObject.SetActive(true);
        curtain.SetCurtain(0f, columnsPerSide, edgeVariation);
        BlockUIInput();
    }

    private void BeginClosing(string sceneName)
    {
        closing = true;
        waitingForSceneLoad = false;
        pendingSceneName = sceneName;

        locked = true;
        firstFrame = true;
        finishPending = false;
        elapsed = 0f;

        overlay.gameObject.SetActive(true);
        curtain.SetCurtain(1f, columnsPerSide, edgeVariation);
        BlockUIInput();
    }

    private void Update()
    {
        if (!locked) return;
        // Also covers an EventSystem created by another script after sceneLoaded.
        BlockUIInput();

        if (waitingForSceneLoad) return;

        if (firstFrame)
        {
            firstFrame = false;
            return;
        }

        if (closing)
        {
            UpdateClosing();
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01((elapsed - Mathf.Max(0f, blackHoldDuration)) /
            Mathf.Max(0.01f, openingDuration));
        int steps = Mathf.Max(1, openingSteps);
        float stepped = progress >= 1f ? 1f : Mathf.Floor(progress * steps) / steps;
        curtain.SetCurtain(stepped, columnsPerSide, edgeVariation);
        if (progress >= 1f) finishPending = true;
    }

    private void UpdateClosing()
    {
        // Wait until the fully black frame has been rendered.
        if (finishPending)
        {
            finishPending = false;
            waitingForSceneLoad = true;

            Time.timeScale = 1f;
            SceneManager.LoadScene(pendingSceneName, LoadSceneMode.Single);
            return;
        }

        elapsed += Time.unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(0.01f, closingDuration));

        int steps = Mathf.Max(1, closingSteps);

        float stepped = progress >= 1f
            ? 0f
            : (steps - Mathf.FloorToInt(progress * steps)) / (float)steps;

        curtain.SetCurtain(stepped, columnsPerSide, edgeVariation);

        if (progress >= 1f)
            finishPending = true;
    }

    private void LateUpdate()
    {
        if (!locked || !finishPending || closing || waitingForSceneLoad) return;
        // All normal Update input reads on this frame are still blocked.
        EndOpening();
    }

    private void BlockUIInput()
    {
        EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        foreach (EventSystem system in systems)
        {
            if (!system.isActiveAndEnabled) continue;
            if (!disabledEventSystems.Contains(system)) disabledEventSystems.Add(system);
            system.enabled = false;
        }
    }

    private void EndOpening()
    {
        finishPending = false;
        closing = false;
        waitingForSceneLoad = false;
        pendingSceneName = null;

        locked = false;
        unlockedFrame = Time.frameCount;
        if (overlay != null) overlay.gameObject.SetActive(false);
        foreach (EventSystem system in disabledEventSystems)
        {
            if (system != null) system.enabled = true;
        }
        disabledEventSystems.Clear();
    }

    private void OnDisable()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EndOpening();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}
