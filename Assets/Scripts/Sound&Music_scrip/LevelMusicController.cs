using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LevelMusicController : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private AudioClip music;
    [SerializeField] private bool loopMusic = true;
    [SerializeField, Range(0f, 1f)] private float normalVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float pauseVolume = 0.2f;

    [Header("UI References")]
    [SerializeField] private GameObject deathScreen;
    [SerializeField] private GameObject pauseScreen;

    private AudioSource audioSource;
    private bool wasDeathScreenActive;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.clip = music;
        audioSource.loop = loopMusic;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;
    }

    private void OnEnable()
    {
        RestartMusic();
    }

    private void Update()
    {
        bool deathActive = IsScreenActive(deathScreen);

        // L'ecran de mort est prioritaire sur la pause.
        if (deathActive)
        {
            if (!wasDeathScreenActive)
                audioSource.Stop();

            wasDeathScreenActive = true;
            return;
        }

        // Si le joueur respawn dans la meme scene, reprendre au debut.
        if (wasDeathScreenActive)
        {
            RestartMusic();
            return;
        }

        audioSource.volume = IsScreenActive(pauseScreen)
            ? pauseVolume : normalVolume;
    }

    // Peut aussi etre appelee depuis un UnityEvent de respawn, si necessaire.
    public void RestartMusic()
    {
        if (audioSource == null) return;

        if (LevelStartGate.IsHoldingMusic(audioSource))
            return;

        if (!audioSource.isActiveAndEnabled)
            return;

        audioSource.Stop();
        wasDeathScreenActive = IsScreenActive(deathScreen);

        if (wasDeathScreenActive ||
            music == null ||
            !isActiveAndEnabled)
        {
            return;
        }

        audioSource.clip = music;
        audioSource.loop = loopMusic;
        audioSource.volume = IsScreenActive(pauseScreen)
            ? pauseVolume : normalVolume;
        audioSource.Play();
    }

    private static bool IsScreenActive(GameObject screen)
    {
        return screen != null && screen.activeInHierarchy;
    }

    private void OnDisable()
    {
        if (audioSource != null)
            audioSource.Stop();
    }
}
