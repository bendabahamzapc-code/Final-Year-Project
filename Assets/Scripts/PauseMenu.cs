
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class PauseMenu : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject inputPanel;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverScreen;

    [Header("Main Menu")]
    [SerializeField] private string mainMenuSceneName = "Main Menu";

    [Header("Camera Transition")]
    [Tooltip("Automatically finds the camera controller if empty.")]
    [SerializeField] private CameraScreenController cameraController;

    private bool isPaused;
    private bool returningToMainMenu;

    private bool pauseRequestedDuringTransition;

    private CameraScreenController subscribedCameraController;

    private void OnEnable()
    {
        FindCameraController();
    }

    private void Start()
    {
        isPaused = false;
        pauseRequestedDuringTransition = false;

        FindCameraController();

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (inputPanel != null)
        {
            inputPanel.SetActive(false);
        }

        // On ne relance le temps que si le joueur
        // n'est pas déjà sur l'écran de mort
        // ou pendant une transition de camera.
        if (!IsGameOver() && !IsCameraTransitioning())
        {
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        // Une demande de pause est deja en attente.
        if (pauseRequestedDuringTransition)
        {
            TryOpenPendingPause();

            // Ignore les appuis supplementaires
            // tant que la demande est en attente.
            return;
        }

        if (
            GameInput.Instance != null &&
            GameInput.Instance.PausePressedThisFrame
        )
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    // =====================================================
    // CAMERA TRANSITION
    // =====================================================

    private void FindCameraController()
    {
        if (cameraController == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
            {
                cameraController =
                    mainCamera.GetComponentInParent<CameraScreenController>();
            }

            if (cameraController == null)
            {
                cameraController =
                    FindFirstObjectByType<CameraScreenController>();
            }
        }

        if (subscribedCameraController == cameraController)
            return;

        if (subscribedCameraController != null)
        {
            subscribedCameraController.OnScreenTransitionEnded -=
                HandleScreenTransitionEnded;
        }

        subscribedCameraController = cameraController;

        if (subscribedCameraController != null)
        {
            subscribedCameraController.OnScreenTransitionEnded +=
                HandleScreenTransitionEnded;
        }
    }

    private bool IsCameraTransitioning()
    {
        return
            cameraController != null &&
            cameraController.isActiveAndEnabled &&
            cameraController.IsScreenTransitioning;
    }

    private void HandleScreenTransitionEnded()
    {
        // Appele directement par la camera
        // des qu'elle termine sa transition.
        TryOpenPendingPause();
    }

    private void TryOpenPendingPause()
    {
        if (!pauseRequestedDuringTransition)
            return;

        // Annule la demande si le joueur meurt,
        // quitte le niveau ou change de scene.
        if (ShouldCancelPendingPause())
        {
            pauseRequestedDuringTransition = false;
            return;
        }

        FindCameraController();

        // Attend que la camera soit arrivee.
        if (IsCameraTransitioning())
            return;

        // Attend egalement la fin du slow motion.
        if (!Mathf.Approximately(Time.timeScale, 1f))
            return;

        pauseRequestedDuringTransition = false;

        PauseGame();
    }

    private bool ShouldCancelPendingPause()
    {
        return
            IsGameOver() ||
            returningToMainMenu ||
            ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked;
    }

    // =====================================================
    // PAUSE
    // =====================================================

    public void PauseGame()
    {
        if (isPaused || ShouldCancelPendingPause())
            return;

        FindCameraController();

        // Si la camera est en transition,
        // memorise la demande sans ouvrir le menu.
        if (IsCameraTransitioning())
        {
            pauseRequestedDuringTransition = true;
            return;
        }

        pauseRequestedDuringTransition = false;

        // Bloque les commandes du personnage
        // dès la frame d'ouverture du menu.
        if (GameInput.Instance != null)
        {
            GameInput.Instance.BlockGameplayInputForCurrentFrame();
        }

        isPaused = true;

        Time.timeScale = 0f;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }

        if (inputPanel != null)
        {
            inputPanel.SetActive(false);
        }
    }

    public void ResumeGame()
    {
        // Empêche le bouton de validation du menu
        // de déclencher une action du personnage.
        if (GameInput.Instance != null)
        {
            GameInput.Instance.BlockGameplayInputForCurrentFrame();
        }

        isPaused = false;
        pauseRequestedDuringTransition = false;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (inputPanel != null)
        {
            inputPanel.SetActive(false);
        }

        /*
         * Très important :
         * si l'écran de mort est actif,
         * on NE relance PAS le temps.
         */
        if (IsGameOver())
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void ShowInputPanel()
    {
        if (inputPanel != null)
        {
            inputPanel.SetActive(true);
        }
    }

    public void HideInputPanel()
    {
        if (inputPanel != null)
        {
            inputPanel.SetActive(false);
        }
    }

    public void ReturnToMainMenu()
    {
        if (returningToMainMenu || ScenePixelTransition.InputLocked) return;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("PauseMenu: main menu scene is missing from the Build Profiles scene list.", this);
            return;
        }

        returningToMainMenu = true;
        pauseRequestedDuringTransition = false;

        // Sauvegarde avant de quitter la scène de jeu.
        SaveSlotManager.SaveNow();

        if (!ScenePixelTransition.LoadSceneWithTransition(mainMenuSceneName))
        {
            returningToMainMenu = false;
        }
    }

    public void ExitGame()
    {
        pauseRequestedDuringTransition = false;

        Time.timeScale = 1f;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private bool IsGameOver()
    {
        return
            gameOverScreen != null &&
            gameOverScreen.activeInHierarchy;
    }

    private void OnDisable()
    {
        pauseRequestedDuringTransition = false;

        if (subscribedCameraController != null)
        {
            subscribedCameraController.OnScreenTransitionEnded -=
                HandleScreenTransitionEnded;
        }

        subscribedCameraController = null;
    }
}
