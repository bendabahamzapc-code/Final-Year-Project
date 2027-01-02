using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

[DisallowMultipleComponent]
[DefaultExecutionOrder(30000)]
public class LevelStartGate : MonoBehaviour
{
    [Header("Level")]
    [SerializeField] private string levelName = "LEVEL 01";

    [Header("UI")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private TMP_Text levelNameText;
    [SerializeField] private TMP_Text pressToPlayText;

    [Header("Blink Animation")]
    [SerializeField, Min(0.01f)] private float blinkInterval = 0.4f;

    [Header("Level Music")]
    [SerializeField] private AudioSource levelMusic;

    [Header("HUD Entrance Animations")]
    [SerializeField]
    private HUDEntranceAnimation[] hudEntranceAnimations;

    private static LevelStartGate instance;

    private bool waiting;
    private bool interfaceVisible;
    private bool inputArmed;
    private float blinkStartTime;
    private int releasedFrame = -1;

    private bool previousAudioPause;

    private bool hudEntrancePlaying;

    private readonly List<EventSystem> disabledEventSystems =
        new List<EventSystem>();

    public static bool InputLocked => instance != null &&
        (instance.waiting || instance.releasedFrame == Time.frameCount);

    public static bool IsHoldingMusic(AudioSource source)
    {
        return instance != null &&
               instance.waiting &&
               instance.levelMusic == source;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            enabled = false;
            return;
        }

        if (startPanel == null ||
            levelNameText == null ||
            pressToPlayText == null)
        {
            Debug.LogError("LevelStartGate: missing UI references.", this);
            enabled = false;
            return;
        }

        if (transform.IsChildOf(startPanel.transform))
        {
            Debug.LogError("LevelStartGate must be outside Start Panel.", this);
            enabled = false;
            return;
        }

        instance = this;

        waiting = true;
        interfaceVisible = false;
        inputArmed = false;

        hudEntrancePlaying = false;

        levelNameText.text = levelName;
        pressToPlayText.text = "PRESS ANY TO PLAY";

        startPanel.SetActive(false);

        Time.timeScale = 0f;

        // Pause all audio while waiting for the player.
        previousAudioPause = AudioListener.pause;
        AudioListener.pause = true;

        StopLevelMusic();

        // Masque les PV, les Gold et les autres
        // elements UI avant le debut du niveau.
        PrepareHUDEntranceAnimations();
    }

    private void Start()
    {
        if (waiting)
            Time.timeScale = 0f;
    }

    private void LateUpdate()
    {
        if (!waiting) return;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Prevent the level music from playing before the level starts.
        if (levelMusic != null && levelMusic.enabled)
            StopLevelMusic();

        // Wait until the pixel transition is completely finished.
        if (ScenePixelTransition.InputLocked) return;

        BlockUIInput();

        // Attend la fin de toutes les animations du HUD.
        // Le joueur reste fige pendant cette phase.
        if (hudEntrancePlaying)
        {
            if (UpdateHUDEntranceAnimations(Time.unscaledDeltaTime))
            {
                BeginLevel();
            }

            return;
        }

        GameInput gameInput = GameInput.Instance;

        if (!interfaceVisible)
        {
            ShowInterface();

            inputArmed = gameInput != null &&
                !gameInput.HasGameplayInputHeld();

            return;
        }

        UpdateBlink();

        if (gameInput == null) return;

        // Ignore inputs held before the interface appeared.
        if (!inputArmed)
        {
            if (!gameInput.HasGameplayInputHeld())
                inputArmed = true;

            return;
        }

        if (gameInput.HasGameplayInputHeld() ||
            gameInput.HasGameplayInputPressedThisFrame())
        {
            // Lance les animations du HUD avant
            // de rendre les commandes au joueur.
            BeginHUDEntrance();
        }
    }

    private void ShowInterface()
    {
        interfaceVisible = true;

        startPanel.SetActive(true);

        pressToPlayText.enabled = true;

        blinkStartTime = Time.unscaledTime;
    }

    private void UpdateBlink()
    {
        float elapsed = Time.unscaledTime - blinkStartTime;

        int blinkStep = Mathf.FloorToInt(
            elapsed / Mathf.Max(0.01f, blinkInterval)
        );

        pressToPlayText.enabled = blinkStep % 2 == 0;
    }

    // =====================================================
    // HUD ENTRANCE ANIMATIONS
    // =====================================================

    private void PrepareHUDEntranceAnimations()
    {
        if (hudEntranceAnimations == null)
            return;

        foreach (HUDEntranceAnimation animation
            in hudEntranceAnimations)
        {
            if (animation == null)
                continue;

            animation.PrepareHidden();
        }
    }

    private void BeginHUDEntrance()
    {
        if (hudEntrancePlaying)
            return;

        hudEntrancePlaying = true;

        // Masque le titre et le texte PRESS ANY TO PLAY.
        startPanel.SetActive(false);

        pressToPlayText.enabled = true;

        // Le joueur ne peut toujours pas bouger.
        Time.timeScale = 0f;

        if (hudEntranceAnimations != null)
        {
            foreach (HUDEntranceAnimation animation
                in hudEntranceAnimations)
            {
                if (animation == null)
                    continue;

                animation.StartEntrance();
            }
        }

        // Si aucune animation n'est configuree,
        // le niveau commence comme auparavant.
        if (UpdateHUDEntranceAnimations(0f))
        {
            BeginLevel();
        }
    }

    private bool UpdateHUDEntranceAnimations(float deltaTime)
    {
        if (hudEntranceAnimations == null ||
            hudEntranceAnimations.Length == 0)
        {
            return true;
        }

        bool allAnimationsFinished = true;

        foreach (HUDEntranceAnimation animation
            in hudEntranceAnimations)
        {
            if (animation == null)
                continue;

            bool finished =
                animation.AdvanceEntrance(deltaTime);

            if (!finished)
            {
                allAnimationsFinished = false;
            }
        }

        return allAnimationsFinished;
    }

    private void FinishHUDEntranceAnimations()
    {
        if (hudEntranceAnimations == null)
            return;

        foreach (HUDEntranceAnimation animation
            in hudEntranceAnimations)
        {
            if (animation == null)
                continue;

            animation.FinishImmediately();
        }
    }

    // =====================================================
    // BEGIN LEVEL
    // =====================================================

    private void BeginLevel()
    {
        FinishHUDEntranceAnimations();

        hudEntrancePlaying = false;

        waiting = false;
        releasedFrame = Time.frameCount;

        startPanel.SetActive(false);

        pressToPlayText.enabled = true;

        RestoreUIInput();

        Time.timeScale = 1f;

        // Resume audio when the level starts.
        AudioListener.pause = previousAudioPause;

        PlayLevelMusic();
    }

    private void StopLevelMusic()
    {
        if (levelMusic == null) return;

        levelMusic.playOnAwake = false;
        levelMusic.Stop();
        levelMusic.enabled = false;
    }

    private void PlayLevelMusic()
    {
        if (levelMusic == null) return;

        if (!levelMusic.gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                "LevelStartGate: Level Music GameObject is inactive.",
                levelMusic
            );

            return;
        }

        levelMusic.enabled = true;

        if (!levelMusic.isActiveAndEnabled)
            return;

        LevelMusicController musicController =
            levelMusic.GetComponent<LevelMusicController>();

        if (musicController != null &&
            musicController.isActiveAndEnabled)
        {
            musicController.RestartMusic();
        }
        else
        {
            levelMusic.Play();
        }
    }

    private void BlockUIInput()
    {
        EventSystem[] systems =
            FindObjectsByType<EventSystem>(FindObjectsSortMode.None);

        foreach (EventSystem system in systems)
        {
            if (!system.isActiveAndEnabled) continue;

            if (!disabledEventSystems.Contains(system))
                disabledEventSystems.Add(system);

            system.enabled = false;
        }
    }

    private void RestoreUIInput()
    {
        foreach (EventSystem system in disabledEventSystems)
        {
            if (system != null)
                system.enabled = true;
        }

        disabledEventSystems.Clear();
    }

    private void OnDisable()
    {
        if (instance != this) return;

        if (waiting)
        {
            waiting = false;

            hudEntrancePlaying = false;

            FinishHUDEntranceAnimations();

            Time.timeScale = 1f;

            AudioListener.pause = previousAudioPause;

            if (startPanel != null)
                startPanel.SetActive(false);
        }

        RestoreUIInput();

        instance = null;
    }
}
