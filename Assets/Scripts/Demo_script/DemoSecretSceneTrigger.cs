using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class DemoSecretSceneTrigger : MonoBehaviour
{
    [Header("Secret Passage")]
    [SerializeField] private DemoSignDialogue signDialogue;

    [Header("Destination Scene")]
    [SerializeField] private string destinationSceneName;

    [Header("Music Fade Out")]
    [SerializeField] private AudioSource levelMusic;

    [SerializeField] private bool fadeOutMusic = true;

    [SerializeField, Min(0f)]
    private float musicFadeDuration = 1f;

    [SerializeField] private AnimationCurve musicFadeCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private bool loadingScene;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        loadingScene = false;

        if (signDialogue == null)
        {
            Debug.LogError(
                "DemoSecretSceneTrigger: Missing sign dialogue.",
                this
            );

            enabled = false;
            return;
        }

        if (string.IsNullOrWhiteSpace(destinationSceneName) ||
            !Application.CanStreamedLevelBeLoaded(
                destinationSceneName))
        {
            Debug.LogError(
                "DemoSecretSceneTrigger: Destination scene is missing from Build Profiles.",
                this
            );

            enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryLoadScene(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryLoadScene(other);
    }

    // =====================================================
    // PLAYER DETECTION
    // =====================================================

    private void TryLoadScene(Collider2D other)
    {
        if (!isActiveAndEnabled ||
            loadingScene ||
            other == null ||
            other.isTrigger)
        {
            return;
        }

        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked ||
            Time.timeScale <= 0f)
        {
            return;
        }

        // Le passage doit avoir ete ouvert
        // apres le dialogue de la pancarte.
        if (signDialogue == null ||
            !signDialogue.IsPassageOpen)
        {
            return;
        }

        Player player =
            other.GetComponentInParent<Player>();

        if (player == null)
            return;

        Rigidbody2D playerBody =
            player.GetComponent<Rigidbody2D>();

        // Ignore les hitboxes d'attaque
        // et les colliders qui ne font pas
        // partie du corps du joueur.
        if (playerBody == null ||
            other.attachedRigidbody != playerBody)
        {
            return;
        }

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health == null || health.IsDead)
            return;

        PlayerHazardRespawn respawn =
            player.GetComponent<PlayerHazardRespawn>();

        if (respawn != null && respawn.IsRespawning)
            return;

        LoadSecretScene();
    }

    // =====================================================
    // SCENE TRANSITION
    // =====================================================

    private void LoadSecretScene()
    {
        if (loadingScene)
            return;

        if (SceneManager.GetActiveScene().name ==
            destinationSceneName)
        {
            return;
        }

        if (!DemoSaveSelection.HasAllThreeCups())
            return;

        loadingScene = true;

        // Enregistre les Gold, les coupes
        // et le temps de jeu avant de quitter.
        SaveSlotManager.SaveNow();

        if (GameInput.Instance != null)
        {
            GameInput.Instance
                .BlockGameplayInputForCurrentFrame();
        }

        bool transitionStarted =
            ScenePixelTransition.LoadSceneWithTransition(
                destinationSceneName
            );

        if (!transitionStarted)
        {
            loadingScene = false;
            return;
        }

        // La musique diminue pendant
        // la fermeture de l'ecran.
        StartMusicFadeOut();

        if (showDebugLogs)
        {
            Debug.Log(
                "Demo: Loading secret scene " +
                destinationSceneName,
                this
            );
        }
    }

    // =====================================================
    // MUSIC FADE OUT
    // =====================================================

    private void StartMusicFadeOut()
    {
        if (!fadeOutMusic || levelMusic == null)
            return;

        StartCoroutine(MusicFadeOutRoutine());
    }

    private IEnumerator MusicFadeOutRoutine()
    {
        if (levelMusic == null)
            yield break;

        float originalVolume =
            levelMusic.volume;

        if (musicFadeDuration <= 0f)
        {
            levelMusic.volume = 0f;
            levelMusic.Stop();
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < musicFadeDuration)
        {
            if (levelMusic == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / musicFadeDuration
            );

            float curveProgress =
                musicFadeCurve != null
                    ? musicFadeCurve.Evaluate(progress)
                    : progress;

            levelMusic.volume = Mathf.Lerp(
                originalVolume,
                0f,
                Mathf.Clamp01(curveProgress)
            );

            yield return null;
        }

        // Arrete completement la musique
        // lorsque le fondu est termine.
        if (levelMusic != null)
        {
            levelMusic.volume = 0f;
            levelMusic.Stop();
        }
    }
}