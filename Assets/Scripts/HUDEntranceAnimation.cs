
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class HUDEntranceAnimation : MonoBehaviour
{
    public enum EntranceDirection
    {
        FromTop,
        FromBottom,
        FromLeft,
        FromRight
    }

    [Header("Entrance Direction")]
    [SerializeField]
    private EntranceDirection entranceDirection =
        EntranceDirection.FromTop;

    [SerializeField, Min(0f)]
    private float entranceDistance = 400f;

    [Header("Entrance Timing")]
    [SerializeField, Min(0f)]
    private float entranceDuration = 0.6f;

    [SerializeField, Min(0f)]
    private float startDelay = 0f;

    [Header("Entrance Curve")]
    [SerializeField]
    private AnimationCurve entranceCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.75f, 1.15f),
            new Keyframe(1f, 1f)
        );

    [Header("Entrance SFX")]
    [SerializeField] private AudioSource audioSource;

    [SerializeField] private AudioClip movementSFX;

    [SerializeField, Range(0f, 1f)]
    private float movementVolume = 1f;

    [Tooltip("Delai du SFX apres le debut du mouvement.")]
    [SerializeField, Min(0f)]
    private float movementSFXDelay = 0f;

    [SerializeField] private AudioClip arrivalSFX;

    [SerializeField, Range(0f, 1f)]
    private float arrivalVolume = 1f;

    [Tooltip("Positif = son avant l'arrivee. Zero = son a l'arrivee. Negatif = son apres l'arrivee.")]
    [SerializeField]
    private float arrivalSFXLeadTime = 0.1f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    private Vector2 finalPosition;
    private Vector2 hiddenPosition;

    private float originalAlpha;
    private float elapsedTime;

    private bool prepared;
    private bool playing;

    private bool movementSoundPlayed;
    private bool arrivalSoundPlayed;

    private Coroutine delayedMovementCoroutine;
    private Coroutine delayedArrivalCoroutine;

    // =====================================================
    // PREPARATION
    // =====================================================

    public void PrepareHidden()
    {
        if (prepared)
            return;

        CancelDelayedMovementSFX();
        CancelDelayedArrivalSFX();

        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (rectTransform == null || canvasGroup == null)
            return;

        PrepareAudioSource();

        // Memorise la position normale du HUD.
        finalPosition = rectTransform.anchoredPosition;

        originalAlpha = canvasGroup.alpha;

        hiddenPosition =
            finalPosition + GetEntranceOffset();

        rectTransform.anchoredPosition =
            hiddenPosition;

        // Masque completement le HUD pendant
        // l'introduction du niveau.
        canvasGroup.alpha = 0f;

        elapsedTime = 0f;

        movementSoundPlayed = false;
        arrivalSoundPlayed = false;

        prepared = true;
        playing = false;
    }

    // =====================================================
    // START ENTRANCE
    // =====================================================

    public void StartEntrance()
    {
        if (!prepared)
        {
            PrepareHidden();
        }

        if (!prepared)
            return;

        CancelDelayedMovementSFX();
        CancelDelayedArrivalSFX();

        elapsedTime = 0f;

        movementSoundPlayed = false;
        arrivalSoundPlayed = false;

        playing = true;

        rectTransform.anchoredPosition =
            hiddenPosition;

        canvasGroup.alpha = 0f;
    }

    // =====================================================
    // UPDATE ENTRANCE
    // =====================================================

    public bool AdvanceEntrance(float deltaTime)
    {
        if (!prepared || !playing)
            return true;

        if (!isActiveAndEnabled)
        {
            FinishImmediately();
            return true;
        }

        // Utilise le temps non ralenti fourni
        // par LevelStartGate.
        elapsedTime += deltaTime;

        // Attend le delai personnalise.
        if (elapsedTime < startDelay)
            return false;

        // Rend le HUD visible au debut
        // de son mouvement.
        canvasGroup.alpha = originalAlpha;

        // Programme le SFX de mouvement
        // avec son propre delai.
        ScheduleMovementSFX();

        if (entranceDuration <= 0f)
        {
            CompleteEntrance();
            return true;
        }

        float animationTime =
            elapsedTime - startDelay;

        float progress = Mathf.Clamp01(
            animationTime / entranceDuration
        );

        float curveProgress =
            entranceCurve != null
            ? entranceCurve.Evaluate(progress)
            : progress;

        // LerpUnclamped permet de depasser
        // la position finale pour creer un rebond.
        rectTransform.anchoredPosition =
            Vector2.LerpUnclamped(
                hiddenPosition,
                finalPosition,
                curveProgress
            );

        // =================================================
        // ARRIVAL SFX TIMING
        // =================================================

        // Une valeur positive avance le son.
        // Une valeur negative le retarde apres
        // la fin de l'animation.

        if (arrivalSFXLeadTime >= 0f)
        {
            float arrivalSoundTime = Mathf.Max(
                0f,
                entranceDuration - arrivalSFXLeadTime
            );

            if (animationTime >= arrivalSoundTime)
            {
                PlayArrivalSFX();
            }
        }

        if (progress >= 1f)
        {
            CompleteEntrance();
            return true;
        }

        return false;
    }

    // =====================================================
    // ENTRANCE DIRECTION
    // =====================================================

    private Vector2 GetEntranceOffset()
    {
        switch (entranceDirection)
        {
            case EntranceDirection.FromTop:

                return Vector2.up *
                    entranceDistance;

            case EntranceDirection.FromBottom:

                return Vector2.down *
                    entranceDistance;

            case EntranceDirection.FromLeft:

                return Vector2.left *
                    entranceDistance;

            case EntranceDirection.FromRight:

                return Vector2.right *
                    entranceDistance;
        }

        return Vector2.zero;
    }

    // =====================================================
    // ENTRANCE SFX
    // =====================================================

    private void PrepareAudioSource()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
            return;

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;

        // Autorise les SFX du HUD pendant
        // que LevelStartGate bloque les autres sons.
        audioSource.ignoreListenerPause = true;
    }

    private void PlayMovementSFX()
    {
        if (movementSoundPlayed)
            return;

        movementSoundPlayed = true;

        if (audioSource == null ||
            !audioSource.isActiveAndEnabled ||
            movementSFX == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            movementSFX,
            movementVolume
        );
    }

    private void PlayArrivalSFX()
    {
        if (arrivalSoundPlayed)
            return;

        arrivalSoundPlayed = true;

        if (audioSource == null ||
            !audioSource.isActiveAndEnabled ||
            arrivalSFX == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            arrivalSFX,
            arrivalVolume
        );
    }

    // =====================================================
    // MOVEMENT SFX TIMING
    // =====================================================

    private void ScheduleMovementSFX()
    {
        // Evite de programmer plusieurs fois
        // le meme SFX pendant l'animation.

        if (movementSoundPlayed ||
            delayedMovementCoroutine != null)
        {
            return;
        }

        if (movementSFXDelay <= 0f)
        {
            PlayMovementSFX();
            return;
        }

        delayedMovementCoroutine =
            StartCoroutine(
                PlayDelayedMovementSFX(
                    movementSFXDelay
                )
            );
    }

    private IEnumerator PlayDelayedMovementSFX(float delay)
    {
        // Delai independant du Time.timeScale.

        yield return new WaitForSecondsRealtime(delay);

        delayedMovementCoroutine = null;

        PlayMovementSFX();
    }

    private void CancelDelayedMovementSFX()
    {
        if (delayedMovementCoroutine != null)
        {
            StopCoroutine(delayedMovementCoroutine);

            delayedMovementCoroutine = null;
        }
    }

    // =====================================================
    // DELAYED ARRIVAL SFX
    // =====================================================

    private IEnumerator PlayDelayedArrivalSFX(float delay)
    {
        // Le delai fonctionne meme lorsque
        // le temps du jeu est encore fige.

        yield return new WaitForSecondsRealtime(delay);

        delayedArrivalCoroutine = null;

        PlayArrivalSFX();
    }

    private void CancelDelayedArrivalSFX()
    {
        if (delayedArrivalCoroutine != null)
        {
            StopCoroutine(delayedArrivalCoroutine);

            delayedArrivalCoroutine = null;
        }
    }

    // =====================================================
    // COMPLETE ENTRANCE
    // =====================================================

    private void CompleteEntrance()
    {
        FinishImmediately();

        // Le SFX ne peut pas etre joue deux fois.
        if (arrivalSoundPlayed)
            return;

        if (arrivalSFXLeadTime < 0f)
        {
            float delay =
                Mathf.Abs(arrivalSFXLeadTime);

            CancelDelayedArrivalSFX();

            // Retarde uniquement le son,
            // sans retarder le debut du gameplay.

            delayedArrivalCoroutine =
                StartCoroutine(
                    PlayDelayedArrivalSFX(delay)
                );
        }
        else
        {
            PlayArrivalSFX();
        }
    }

    // =====================================================
    // FINISH ENTRANCE
    // =====================================================

    public void FinishImmediately()
    {
        if (!prepared)
            return;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition =
                finalPosition;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = originalAlpha;
        }

        playing = false;
        prepared = false;

        elapsedTime = 0f;
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDisable()
    {
        CancelDelayedMovementSFX();
        CancelDelayedArrivalSFX();
    }

    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        entranceDistance =
            Mathf.Max(0f, entranceDistance);

        entranceDuration =
            Mathf.Max(0f, entranceDuration);

        startDelay =
            Mathf.Max(0f, startDelay);

        movementSFXDelay =
            Mathf.Max(0f, movementSFXDelay);

        // Arrival SFX Lead Time accepte volontairement
        // les valeurs positives et negatives.
    }
}
