using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(31000)]
public class DialogueMusicController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private AudioSource levelMusic;

    [Header("Dialogue Music Volume")]
    [Tooltip("Pourcentage du volume normal pendant un dialogue.")]
    [SerializeField, Range(0f, 1f)]
    private float dialogueMusicMultiplier = 0.35f;

    [Header("Volume Transition")]
    [SerializeField, Min(0f)]
    private float fadeDownDuration = 0.4f;

    [SerializeField, Min(0f)]
    private float fadeUpDuration = 0.6f;

    private float originalVolume;
    private float startVolume;
    private float targetVolume;

    private float fadeTimer;
    private float fadeDuration;

    private bool wasDialogueActive;
    private bool isFading;
    private bool volumeControlled;

    private void Awake()
    {
        if (dialogueManager == null)
        {
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();
        }

        if (levelMusic == null)
        {
            levelMusic = GetComponent<AudioSource>();
        }
    }

    private void LateUpdate()
    {
        if (levelMusic == null)
            return;

        bool dialogueActive =
            dialogueManager != null &&
            dialogueManager.isActiveAndEnabled &&
            dialogueManager.IsDialogueActive;

        bool dialogueStarted =
            dialogueActive && !wasDialogueActive;

        bool dialogueEnded =
            !dialogueActive && wasDialogueActive;

        wasDialogueActive = dialogueActive;

        // =================================================
        // DEBUT DU DIALOGUE
        // =================================================

        if (dialogueStarted)
        {
            // Memorise le volume normal de la musique.
            if (!volumeControlled)
            {
                originalVolume = levelMusic.volume;
                volumeControlled = true;
            }

            StartVolumeFade(
                originalVolume * dialogueMusicMultiplier,
                fadeDownDuration
            );
        }

        // =================================================
        // FIN DU DIALOGUE
        // =================================================

        if (dialogueEnded)
        {
            StartVolumeFade(
                originalVolume,
                fadeUpDuration
            );
        }

        UpdateVolumeFade();

        // =================================================
        // MAINTIEN DU VOLUME PENDANT LE DIALOGUE
        // =================================================

        // Maintient la musique au volume reduit
        // pendant toute la duree de la conversation,
        // meme lorsque le fondu est termine.

        if (dialogueActive && !isFading)
        {
            levelMusic.volume = Mathf.Clamp01(
                originalVolume * dialogueMusicMultiplier
            );
        }
    }

    // =====================================================
    // VOLUME TRANSITION
    // =====================================================

    private void StartVolumeFade(float volume, float duration)
    {
        startVolume = levelMusic.volume;
        targetVolume = Mathf.Clamp01(volume);

        fadeDuration = duration;
        fadeTimer = 0f;

        isFading = true;

        if (fadeDuration <= 0f)
        {
            FinishVolumeFade();
        }
    }

    private void UpdateVolumeFade()
    {
        if (!isFading)
            return;

        fadeTimer += Time.unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            fadeTimer / Mathf.Max(0.0001f, fadeDuration)
        );

        float smoothProgress =
            Mathf.SmoothStep(0f, 1f, progress);

        levelMusic.volume = Mathf.Lerp(
            startVolume,
            targetVolume,
            smoothProgress
        );

        if (progress >= 1f)
        {
            FinishVolumeFade();
        }
    }

    private void FinishVolumeFade()
    {
        levelMusic.volume = targetVolume;

        isFading = false;

        // Libere le controle du volume uniquement
        // lorsque le dialogue est termine.

        if (!wasDialogueActive)
        {
            volumeControlled = false;
        }
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDisable()
    {
        if (levelMusic != null && volumeControlled)
        {
            levelMusic.volume = originalVolume;
        }

        isFading = false;
        wasDialogueActive = false;
        volumeControlled = false;
    }
}