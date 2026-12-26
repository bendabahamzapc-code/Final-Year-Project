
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

    private bool isPaused;
    private bool returningToMainMenu;

    private void Start()
    {
        isPaused = false;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (inputPanel != null)
        {
            inputPanel.SetActive(false);
        }

        // On ne relance le temps que si le joueur
        // n'est pas déjà sur l'écran de mort.
        if (!IsGameOver())
        {
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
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

    public void PauseGame()
    {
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

        // Sauvegarde avant de quitter la scène de jeu.
        SaveSlotManager.SaveNow();

        if (!ScenePixelTransition.LoadSceneWithTransition(mainMenuSceneName))
        {
            returningToMainMenu = false;
        }
    }

    public void ExitGame()
    {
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
}
