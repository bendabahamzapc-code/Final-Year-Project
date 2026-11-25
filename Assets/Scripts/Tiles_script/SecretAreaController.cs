using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class SecretAreaController : MonoBehaviour
{
    // =====================================================
    // REFERENCES
    // =====================================================

    [Header("Secret Cover")]

    [Tooltip("La Tilemap qui cache cette zone secrète.")]
    [SerializeField]
    private Tilemap secretCoverTilemap;


    // =====================================================
    // FADE
    // =====================================================

    [Header("Fade")]

    [Tooltip(
        "Temps nécessaire pour que le décor devienne invisible."
    )]
    [SerializeField]
    private float revealFadeDuration = 0.4f;


    [Tooltip(
        "Temps nécessaire pour que le décor réapparaisse au reset."
    )]
    [SerializeField]
    private float resetFadeDuration = 0.25f;


    // =====================================================
    // STATE
    // =====================================================

    [Header("State")]

    [SerializeField]
    private bool startCovered = true;


    private bool isRevealed;

    private TilemapRenderer secretCoverRenderer;

    private Coroutine fadeCoroutine;


    public bool IsRevealed
    {
        get
        {
            return isRevealed;
        }
    }


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        if (secretCoverTilemap != null)
        {
            secretCoverRenderer =
                secretCoverTilemap.GetComponent<TilemapRenderer>();
        }
    }


    private void Start()
    {
        if (startCovered)
        {
            SetCoverImmediately(
                true
            );
        }
        else
        {
            SetCoverImmediately(
                false
            );
        }
    }


    // =====================================================
    // REVEAL
    // =====================================================

    public void RevealSecret()
    {
        if (isRevealed)
        {
            return;
        }


        isRevealed =
            true;


        if (secretCoverTilemap == null)
        {
            return;
        }


        if (fadeCoroutine != null)
        {
            StopCoroutine(
                fadeCoroutine
            );
        }


        /*
         * Le renderer doit rester actif
         * pendant le fondu.
         */
        if (secretCoverRenderer != null)
        {
            secretCoverRenderer.enabled =
                true;
        }


        fadeCoroutine =
            StartCoroutine(
                FadeCover(
                    0f,
                    revealFadeDuration,
                    true
                )
            );
    }


    // =====================================================
    // RESET
    // =====================================================

    public void ResetSecret()
    {
        isRevealed =
            false;


        if (secretCoverTilemap == null)
        {
            return;
        }


        if (fadeCoroutine != null)
        {
            StopCoroutine(
                fadeCoroutine
            );
        }


        /*
         * On réactive la Tilemap avant
         * de commencer à la faire réapparaître.
         */
        if (secretCoverRenderer != null)
        {
            secretCoverRenderer.enabled =
                true;
        }


        fadeCoroutine =
            StartCoroutine(
                FadeCover(
                    1f,
                    resetFadeDuration,
                    false
                )
            );
    }


    // =====================================================
    // FADE
    // =====================================================

    private IEnumerator FadeCover(
        float targetAlpha,
        float duration,
        bool disableRendererWhenFinished
    )
    {
        if (secretCoverTilemap == null)
        {
            yield break;
        }


        Color currentColor =
            secretCoverTilemap.color;


        float startAlpha =
            currentColor.a;


        // =================================================
        // INSTANT
        // =================================================

        if (duration <= 0f)
        {
            currentColor.a =
                targetAlpha;


            secretCoverTilemap.color =
                currentColor;


            if (
                disableRendererWhenFinished &&
                secretCoverRenderer != null
            )
            {
                secretCoverRenderer.enabled =
                    false;
            }


            fadeCoroutine =
                null;


            yield break;
        }


        // =================================================
        // PROGRESSIVE FADE
        // =================================================

        float timer =
            0f;


        while (timer < duration)
        {
            timer +=
                Time.deltaTime;


            float progress =
                Mathf.Clamp01(
                    timer /
                    duration
                );


            currentColor.a =
                Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    progress
                );


            secretCoverTilemap.color =
                currentColor;


            yield return null;
        }


        // =================================================
        // FINAL VALUE
        // =================================================

        currentColor.a =
            targetAlpha;


        secretCoverTilemap.color =
            currentColor;


        // =================================================
        // DISABLE WHEN INVISIBLE
        // =================================================

        if (
            disableRendererWhenFinished &&
            secretCoverRenderer != null
        )
        {
            secretCoverRenderer.enabled =
                false;
        }


        fadeCoroutine =
            null;
    }


    // =====================================================
    // IMMEDIATE STATE
    // =====================================================

    private void SetCoverImmediately(
        bool visible
    )
    {
        if (secretCoverTilemap == null)
        {
            return;
        }


        if (fadeCoroutine != null)
        {
            StopCoroutine(
                fadeCoroutine
            );


            fadeCoroutine =
                null;
        }


        Color color =
            secretCoverTilemap.color;


        color.a =
            visible
                ? 1f
                : 0f;


        secretCoverTilemap.color =
            color;


        if (secretCoverRenderer != null)
        {
            secretCoverRenderer.enabled =
                visible;
        }


        isRevealed =
            !visible;
    }


    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        revealFadeDuration =
            Mathf.Max(
                0f,
                revealFadeDuration
            );


        resetFadeDuration =
            Mathf.Max(
                0f,
                resetFadeDuration
            );
    }
}