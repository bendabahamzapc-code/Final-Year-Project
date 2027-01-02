
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class DemoEndScreen : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup messageGroup;
    [SerializeField] private Button mainMenuButton;

    [Header("Animation Settings")]
    [SerializeField, Min(0f)]
    private float messageFadeDuration = 1f;

    [SerializeField, Min(0f)]
    private float buttonAppearanceDelay = 3f;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName =
        "Main Menu";

    private bool buttonReady;
    private bool returningToMenu;

    private void Awake()
    {
        if (messageGroup != null)
        {
            messageGroup.alpha = 0f;
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.interactable = false;
            mainMenuButton.gameObject.SetActive(false);
        }
    }

    private IEnumerator Start()
    {
        if (messageGroup == null || mainMenuButton == null)
        {
            Debug.LogError(
                "DemoEndScreen: Missing UI references.",
                this
            );

            yield break;
        }

        // Wait for the opening pixel transition.
        while (ScenePixelTransition.InputLocked)
        {
            yield return null;
        }

        // Display the ending message.
        yield return FadeMessage();

        // Give the player time to read.
        yield return new WaitForSecondsRealtime(
            buttonAppearanceDelay
        );

        // Display the Main Menu button.
        mainMenuButton.gameObject.SetActive(true);
        mainMenuButton.interactable = true;

        buttonReady = true;

        yield return null;

        // Keyboard and controller navigation.
        if (EventSystem.current != null &&
            EventSystem.current.isActiveAndEnabled)
        {
            EventSystem.current.SetSelectedGameObject(
                mainMenuButton.gameObject
            );
        }
    }

    private IEnumerator FadeMessage()
    {
        float elapsed = 0f;

        while (elapsed < messageFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / messageFadeDuration
            );

            messageGroup.alpha = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            yield return null;
        }

        messageGroup.alpha = 1f;
    }

    public void ReturnToMainMenu()
    {
        if (!buttonReady || returningToMenu)
            return;

        if (ScenePixelTransition.InputLocked)
            return;

        returningToMenu = true;
        mainMenuButton.interactable = false;

        bool transitionStarted = ScenePixelTransition
            .LoadSceneWithTransition(mainMenuSceneName);

        if (!transitionStarted)
        {
            returningToMenu = false;
            mainMenuButton.interactable = true;
        }
    }
}
