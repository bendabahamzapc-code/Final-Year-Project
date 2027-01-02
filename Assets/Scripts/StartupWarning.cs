
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;

[DisallowMultipleComponent]
public class StartupWarning : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup warningGroup;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text warningText;
    [SerializeField] private TMP_Text continueText;

    [Header("Warning Message")]
    [SerializeField] private string warningTitle =
        "DEVELOPMENT BUILD";

    [SerializeField, TextArea(5, 15)]
    private string warningMessage =
        "This is an unfinished, non-commercial prototype intended for private playtesting.\n\n" +
        "Some music tracks are temporary placeholders and belong to their respective copyright holders.\n\n" +
        "These tracks are intended to be replaced before any public release.\n\n" +
        "Please do not redistribute this build or publicly share gameplay footage.";

    [SerializeField] private string continueMessage =
        "PRESS ANY BUTTON TO CONTINUE";

    [Header("Animation Settings")]
    [SerializeField, Min(0f)]
    private float fadeInDuration = 0.8f;

    [SerializeField, Min(0f)]
    private float fadeOutDuration = 0.8f;

    [SerializeField, Min(0f)]
    private float minimumReadingTime = 2f;

    [SerializeField, Min(0.01f)]
    private float blinkInterval = 0.4f;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName =
        "Main Menu";

    private IEnumerator Start()
    {
        if (warningGroup == null ||
            titleText == null ||
            warningText == null ||
            continueText == null)
        {
            Debug.LogError(
                "StartupWarning: Missing UI references.",
                this
            );

            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            mainMenuSceneName))
        {
            Debug.LogError(
                "StartupWarning: Main Menu scene is missing.",
                this
            );

            yield break;
        }

        titleText.text = warningTitle;
        warningText.text = warningMessage;
        continueText.text = continueMessage;

        warningGroup.alpha = 0f;
        warningGroup.interactable = false;
        warningGroup.blocksRaycasts = false;

        continueText.enabled = false;

        // Apparition progressive du message.
        yield return FadeWarning(
            0f,
            1f,
            fadeInDuration
        );

        // Temps minimum de lecture.
        yield return new WaitForSecondsRealtime(
            minimumReadingTime
        );

        // Attend une nouvelle pression du joueur.
        yield return WaitForPlayerInput();

        continueText.enabled = true;

        // Disparition progressive du message.
        yield return FadeWarning(
            1f,
            0f,
            fadeOutDuration
        );

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            mainMenuSceneName,
            LoadSceneMode.Single
        );
    }

    // =====================================================
    // FADE ANIMATION
    // =====================================================

    private IEnumerator FadeWarning(
        float startAlpha,
        float targetAlpha,
        float duration
    )
    {
        warningGroup.alpha = startAlpha;

        if (duration <= 0f)
        {
            warningGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            float smoothProgress = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            warningGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                smoothProgress
            );

            yield return null;
        }

        warningGroup.alpha = targetAlpha;
    }

    // =====================================================
    // PLAYER INPUT
    // =====================================================

    private IEnumerator WaitForPlayerInput()
    {
        float blinkStartTime = Time.unscaledTime;

        continueText.enabled = true;

        // Attend la prochaine frame avant
        // d'autoriser la validation.
        yield return null;

        while (true)
        {
            float elapsed =
                Time.unscaledTime - blinkStartTime;

            int blinkStep = Mathf.FloorToInt(
                elapsed / Mathf.Max(0.01f, blinkInterval)
            );

            continueText.enabled =
                blinkStep % 2 == 0;

            if (AnyButtonPressed())
                yield break;

            yield return null;
        }
    }

    private bool AnyButtonPressed()
    {
        foreach (InputDevice device in InputSystem.devices)
        {
            bool supportedDevice =
                device is Keyboard ||
                device is Mouse ||
                device is Gamepad ||
                device is Joystick ||
                string.Equals(
                    device.description.interfaceName,
                    "HID",
                    System.StringComparison.OrdinalIgnoreCase
                );

            if (!supportedDevice || !device.enabled)
                continue;

            foreach (InputControl control in device.allControls)
            {
                if (control is ButtonControl button &&
                    !button.noisy &&
                    button.wasPressedThisFrame)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
