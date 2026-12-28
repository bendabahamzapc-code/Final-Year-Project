
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-150)]
public class DialogueManager : MonoBehaviour
{
    private enum DialogueState
    {
        Closed,
        Opening,
        Talking,
        Closing,
        ReleasingInputs
    }

    [Header("Player Reference")]
    [SerializeField] private Player player;

    [Header("Player Dialogue")]
    [SerializeField] private Sprite playerPortrait;
    [SerializeField] private AudioClip playerDialogueVoice;

    [Header("Dialogue UI")]
    [SerializeField] private RectTransform dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Image portraitImage;

    [Header("Input System")]
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference pauseAction;

    [SerializeField]
    private InputActionReference[] gameplayActions =
        new InputActionReference[5];

    [SerializeField, Range(0.05f, 0.9f)]
    private float inputReleaseThreshold = 0.2f;

    [Header("Text Animation")]
    [SerializeField, Min(1f)]
    private float charactersPerSecond = 35f;

    [Header("Panel Animation")]
    [SerializeField, Min(0f)]
    private float slideDuration = 0.35f;

    [SerializeField, Min(0f)]
    private float slideDistance = 350f;

    [Header("Dialogue Sound")]
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private AudioClip defaultVoiceClip;

    [SerializeField, Range(0f, 1f)]
    private float voiceVolume = 0.5f;

    [SerializeField, Min(1)]
    private int charactersPerSound = 2;

    [SerializeField]
    private Vector2 voicePitchRange =
        new Vector2(0.95f, 1.05f);

    private DialogueState state = DialogueState.Closed;

    private PlayerHealth playerHealth;

    private PNJDialogue nearbyNPC;
    private PNJDialogue currentNPC;

    private int currentLineIndex;

    private int visibleCharacters;
    private int totalCharacters;
    private int soundCharacterCounter;

    private float characterTimer;

    private Vector2 visiblePanelPosition;
    private Vector2 hiddenPanelPosition;

    private float slideProgress;

    private bool inputArmed;
    private bool wasPaused;
    private bool ownsInteractAction;

    private int closingFrame;

    private float originalVoicePitch = 1f;

    private readonly List<InputAction> lockedActions =
        new List<InputAction>();

    private readonly List<InputAction> dialogueInputCopies =
        new List<InputAction>();

    public bool IsDialogueActive =>
        state != DialogueState.Closed;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (dialoguePanel == null ||
            dialogueText == null ||
            portraitImage == null)
        {
            Debug.LogError(
                "DialogueManager: Missing UI references.",
                this
            );

            enabled = false;
            return;
        }

        if (dialoguePanel.gameObject == gameObject)
        {
            Debug.LogError(
                "DialogueManager must be outside DialoguePanel.",
                this
            );

            enabled = false;
            return;
        }

        if (!ValidateInputReferences())
        {
            enabled = false;
            return;
        }

        visiblePanelPosition =
            dialoguePanel.anchoredPosition;

        hiddenPanelPosition =
            visiblePanelPosition +
            Vector2.up * slideDistance;

        dialoguePanel.anchoredPosition =
            hiddenPanelPosition;

        dialoguePanel.gameObject.SetActive(false);

        dialogueText.text = "";
        dialogueText.maxVisibleCharacters = 0;

        if (voiceSource != null)
        {
            originalVoicePitch = voiceSource.pitch;

            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.spatialBlend = 0f;
        }
    }

    private void OnEnable()
    {
        if (interactAction == null)
            return;

        ownsInteractAction =
            !interactAction.action.enabled;

        if (ownsInteractAction)
            interactAction.action.Enable();
    }

    private void Start()
    {
        FindPlayer();
    }

    private void FindPlayer()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();

        if (player != null)
        {
            playerHealth =
                player.GetComponent<PlayerHealth>();
        }
    }

    private bool ValidateInputReferences()
    {
        if (interactAction == null ||
            pauseAction == null ||
            interactAction.action == null ||
            pauseAction.action == null ||
            gameplayActions == null ||
            gameplayActions.Length < 5)
        {
            Debug.LogError(
                "DialogueManager: Missing Input Action references.",
                this
            );

            return false;
        }

        HashSet<InputAction> uniqueActions =
            new HashSet<InputAction>();

        uniqueActions.Add(interactAction.action);

        if (!uniqueActions.Add(pauseAction.action))
        {
            Debug.LogError(
                "DialogueManager: Interact and Pause must be separate actions.",
                this
            );

            return false;
        }

        foreach (InputActionReference reference in gameplayActions)
        {
            if (reference == null ||
                reference.action == null ||
                !uniqueActions.Add(reference.action))
            {
                Debug.LogError(
                    "DialogueManager: Invalid or duplicate gameplay action.",
                    this
                );

                return false;
            }
        }

        return true;
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked)
        {
            if (IsDialogueActive)
                CloseImmediately();

            HideAllPromptsImmediately();
            return;
        }

        if (player == null)
            FindPlayer();

        if (player == null ||
            (playerHealth != null && playerHealth.IsDead))
        {
            if (IsDialogueActive)
                CloseImmediately();

            HideAllPromptsImmediately();
            return;
        }

        if (IsDialogueActive && currentNPC == null)
        {
            CloseImmediately();
            return;
        }

        // Maintient les actions de gameplay desactivees
        // pendant toute la discussion.
        if (IsDialogueActive)
        {
            foreach (InputAction action in lockedActions)
            {
                if (action.enabled)
                    action.Disable();
            }
        }

        // Pause et Game Over.
        if (Time.timeScale <= 0f)
        {
            if (!wasPaused)
                StopVoice();

            wasPaused = true;
            inputArmed = false;

            return;
        }

        // Evite que la touche de reprise du menu
        // fasse avancer accidentellement le dialogue.
        if (wasPaused)
        {
            wasPaused = false;
            inputArmed = false;
            return;
        }

        if (pauseAction.action.WasPressedThisFrame())
        {
            inputArmed = false;
            return;
        }

        switch (state)
        {
            case DialogueState.Closed:

                UpdateNearbyNPC();

                if (nearbyNPC != null &&
                    interactAction.action.WasPressedThisFrame())
                {
                    TryStartDialogue(nearbyNPC);
                }

                break;

            case DialogueState.Opening:

                UpdatePanelOpening();

                break;

            case DialogueState.Talking:

                UpdateTextAnimation();
                HandleDialogueInput();

                break;

            case DialogueState.Closing:

                UpdatePanelClosing();

                break;

            case DialogueState.ReleasingInputs:

                UpdateInputRelease();

                break;
        }
    }

    // =====================================================
    // NPC DETECTION
    // =====================================================

    private void UpdateNearbyNPC()
    {
        nearbyNPC = null;

        float closestDistance = float.MaxValue;

        foreach (PNJDialogue npc in PNJDialogue.ActiveNPCs)
        {
            if (npc == null || !npc.isActiveAndEnabled)
                continue;

            if (!npc.IsPlayerInRange(player.transform.position))
                continue;

            float distance = Vector2.Distance(
                player.transform.position,
                npc.InteractionPosition
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearbyNPC = npc;
            }
        }

        foreach (PNJDialogue npc in PNJDialogue.ActiveNPCs)
        {
            if (npc != null)
                npc.SetPromptVisible(npc == nearbyNPC);
        }
    }

    private void HideAllPromptsImmediately()
    {
        foreach (PNJDialogue npc in PNJDialogue.ActiveNPCs)
        {
            if (npc != null)
                npc.HidePromptImmediately();
        }

        nearbyNPC = null;
    }

    // =====================================================
    // START DIALOGUE
    // =====================================================

    private void TryStartDialogue(PNJDialogue npc)
    {
        if (IsDialogueActive ||
            npc == null ||
            !npc.HasDialogue)
        {
            return;
        }

        // Evite de commencer une discussion pendant
        // un saut, un knockback ou une action de grappin.
        if (!player.IsGrounded() ||
            player.IsChargingGrapple ||
            player.IsGrappleActionLocked)
        {
            return;
        }

        if (playerHealth != null &&
            playerHealth.IsKnockedBack)
        {
            return;
        }

        if (!CanLockGameplayInputs())
            return;

        currentNPC = npc;
        currentLineIndex = 0;

        LockGameplayInputs();

        npc.SetPromptVisible(false);

        nearbyNPC = null;
        inputArmed = false;

        slideProgress = 0f;

        dialoguePanel.anchoredPosition =
            hiddenPanelPosition;

        dialoguePanel.gameObject.SetActive(true);

        PrepareCurrentLine();

        state = DialogueState.Opening;
    }

    // =====================================================
    // GAMEPLAY INPUT LOCK
    // =====================================================

    private bool CanLockGameplayInputs()
    {
        foreach (InputActionReference reference in gameplayActions)
        {
            InputAction action = reference.action;

            if (!action.enabled)
                return false;

            // Autorise les touches partagees entre
            // le gameplay et l'interaction.
            // Exemple : direction haut pour grimper
            // aux cordes et parler aux PNJ.
        }

        return true;
    }

    private void LockGameplayInputs()
    {
        foreach (InputActionReference reference in gameplayActions)
        {
            InputAction original = reference.action;

            if (!original.enabled)
                continue;

            // Copie utilisee exclusivement par les dialogues.
            // Elle n'est pas lue par GameInput.
            InputAction copy = original.Clone();

            copy.wantsInitialStateCheck = true;

            dialogueInputCopies.Add(copy);
            lockedActions.Add(original);

            original.Disable();
            copy.Enable();
        }
    }

    private void RestoreGameplayInputs()
    {
        foreach (InputAction copy in dialogueInputCopies)
        {
            copy.Disable();
            copy.Dispose();
        }

        dialogueInputCopies.Clear();

        foreach (InputAction original in lockedActions)
        {
            original.Enable();
        }

        lockedActions.Clear();
    }

    private bool GameplayControlsAreNeutral()
    {
        foreach (InputAction copy in dialogueInputCopies)
        {
            if (copy.IsPressed())
                return false;

            if (copy.GetControlMagnitude() >
                inputReleaseThreshold)
            {
                return false;
            }
        }

        return true;
    }

    private void UpdateInputRelease()
    {
        // Attend au minimum la frame suivante.
        if (Time.frameCount <= closingFrame)
            return;

        // Le joueur doit relacher les commandes
        // avant de retrouver le controle du personnage.
        if (!GameplayControlsAreNeutral())
            return;

        RestoreGameplayInputs();

        currentNPC = null;
        state = DialogueState.Closed;
    }

    // =====================================================
    // DIALOGUE INPUT
    // =====================================================

    private void HandleDialogueInput()
    {
        bool pressed = AnyDialogueInputPressed();

        if (!inputArmed)
        {
            if (!interactAction.action.IsPressed() &&
                GameplayControlsAreNeutral())
            {
                inputArmed = true;
            }

            return;
        }

        if (!pressed)
            return;

        if (visibleCharacters < totalCharacters)
        {
            RevealCompleteLine();
        }
        else
        {
            NextLine();
        }
    }

    private bool AnyDialogueInputPressed()
    {
        // La touche d'interaction permet aussi de continuer.
        if (interactAction.action.WasPressedThisFrame())
            return true;

        // Detecte les commandes de gameplay,
        // notamment les axes des manettes.
        foreach (InputAction copy in dialogueInputCopies)
        {
            if (copy.WasPressedThisFrame())
                return true;
        }

        // Detecte les autres boutons du clavier,
        // de la souris et des manettes reconnues.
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

    // =====================================================
    // TEXT ANIMATION
    // =====================================================

    private void PrepareCurrentLine()
    {
        PNJDialogue.DialogueLine line =
            currentNPC.Dialogues[currentLineIndex];

        StopVoice();

        visibleCharacters = 0;
        characterTimer = 0f;
        soundCharacterCounter = 0;

        dialogueText.maxVisibleCharacters = 0;

        dialogueText.text =
            line != null ? line.text ?? "" : "";

        // Le texte complet est calcule avant
        // de commencer a reveler les lettres.
        dialogueText.ForceMeshUpdate();

        totalCharacters =
            dialogueText.textInfo.characterCount;

        // =================================================
        // SPEAKER PORTRAIT
        // =================================================

        bool isPlayerSpeaking =
            line != null &&
            line.speaker == PNJDialogue.Speaker.Player;

        // Selectionne le portrait par defaut
        // en fonction du personnage qui parle.
        Sprite defaultSpeakerPortrait =
            isPlayerSpeaking
                ? playerPortrait
                : currentNPC.DefaultPortrait;

        // Un portrait personnalise sur la bulle
        // reste prioritaire sur le portrait par defaut.
        Sprite portrait =
            line != null && line.portrait != null
                ? line.portrait
                : defaultSpeakerPortrait;

        portraitImage.sprite = portrait;
        portraitImage.enabled = portrait != null;
    }

    private void UpdateTextAnimation()
    {
        if (visibleCharacters >= totalCharacters)
            return;

        characterTimer +=
            Time.deltaTime * charactersPerSecond;

        int charactersToReveal =
            Mathf.FloorToInt(characterTimer);

        if (charactersToReveal <= 0)
            return;

        characterTimer -= charactersToReveal;

        int previousVisibleCharacters =
            visibleCharacters;

        visibleCharacters = Mathf.Min(
            visibleCharacters + charactersToReveal,
            totalCharacters
        );

        dialogueText.maxVisibleCharacters =
            visibleCharacters;

        bool shouldPlaySound = false;

        for (int i = previousVisibleCharacters;
            i < visibleCharacters;
            i++)
        {
            char character =
                dialogueText.textInfo.characterInfo[i].character;

            if (char.IsWhiteSpace(character))
                continue;

            soundCharacterCounter++;

            if (soundCharacterCounter >= charactersPerSound)
            {
                soundCharacterCounter = 0;
                shouldPlaySound = true;
            }
        }

        if (shouldPlaySound)
            PlayVoiceSound();
    }

    private void RevealCompleteLine()
    {
        visibleCharacters = totalCharacters;

        dialogueText.maxVisibleCharacters =
            totalCharacters;

        StopVoice();
    }

    private void NextLine()
    {
        currentLineIndex++;

        if (currentLineIndex >= currentNPC.Dialogues.Length)
        {
            BeginClosing();
            return;
        }

        PrepareCurrentLine();
    }

    // =====================================================
    // PANEL ANIMATION
    // =====================================================

    private void UpdatePanelOpening()
    {
        if (slideDuration <= 0f)
        {
            slideProgress = 1f;
        }
        else
        {
            slideProgress = Mathf.MoveTowards(
                slideProgress,
                1f,
                Time.deltaTime / slideDuration
            );
        }

        ApplyPanelPosition();

        if (slideProgress >= 1f)
        {
            state = DialogueState.Talking;
            inputArmed = false;
        }
    }

    private void BeginClosing()
    {
        StopVoice();

        state = DialogueState.Closing;
        inputArmed = false;
    }

    private void UpdatePanelClosing()
    {
        if (slideDuration <= 0f)
        {
            slideProgress = 0f;
        }
        else
        {
            slideProgress = Mathf.MoveTowards(
                slideProgress,
                0f,
                Time.deltaTime / slideDuration
            );
        }

        ApplyPanelPosition();

        if (slideProgress <= 0f)
        {
            dialoguePanel.gameObject.SetActive(false);

            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = 0;

            closingFrame = Time.frameCount;

            state = DialogueState.ReleasingInputs;
        }
    }

    private void ApplyPanelPosition()
    {
        float smoothProgress =
            Mathf.SmoothStep(0f, 1f, slideProgress);

        dialoguePanel.anchoredPosition =
            Vector2.Lerp(
                hiddenPanelPosition,
                visiblePanelPosition,
                smoothProgress
            );
    }

    // =====================================================
    // AUDIO
    // =====================================================

    private void PlayVoiceSound()
    {
        if (voiceSource == null)
            return;

        if (currentNPC == null ||
            currentNPC.Dialogues == null ||
            currentLineIndex < 0 ||
            currentLineIndex >= currentNPC.Dialogues.Length)
        {
            return;
        }

        PNJDialogue.DialogueLine line =
            currentNPC.Dialogues[currentLineIndex];

        // =================================================
        // SPEAKER VOICE
        // =================================================

        bool isPlayerSpeaking =
            line != null &&
            line.speaker == PNJDialogue.Speaker.Player;

        // Utilise automatiquement la voix
        // du personnage qui parle.
        AudioClip clip =
            isPlayerSpeaking
                ? playerDialogueVoice
                : currentNPC.DialogueVoice;

        // Voix de secours si aucune voix
        // specifique n'est renseignee.
        if (clip == null)
            clip = defaultVoiceClip;

        if (clip == null)
            return;

        // Redemarre le son pour chaque nouveau
        // declenchement sans superposer les SFX.
        // Conserve l'effet de voix type Undertale.
        voiceSource.Stop();

        float minPitch = Mathf.Max(
            0.01f,
            Mathf.Min(
                voicePitchRange.x,
                voicePitchRange.y
            )
        );

        float maxPitch = Mathf.Max(
            minPitch,
            Mathf.Max(
                voicePitchRange.x,
                voicePitchRange.y
            )
        );

        voiceSource.pitch =
            Random.Range(minPitch, maxPitch);

        voiceSource.PlayOneShot(
            clip,
            voiceVolume
        );
    }

    private void StopVoice()
    {
        if (voiceSource == null)
            return;

        voiceSource.Stop();
        voiceSource.pitch = originalVoicePitch;
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void CloseImmediately()
    {
        StopVoice();

        RestoreGameplayInputs();

        state = DialogueState.Closed;

        currentNPC = null;
        currentLineIndex = 0;

        inputArmed = false;

        if (dialoguePanel != null)
        {
            dialoguePanel.anchoredPosition =
                hiddenPanelPosition;

            if (dialoguePanel.gameObject != gameObject)
                dialoguePanel.gameObject.SetActive(false);
        }

        if (dialogueText != null)
        {
            dialogueText.text = "";
            dialogueText.maxVisibleCharacters = 0;
        }
    }

    private void OnDisable()
    {
        CloseImmediately();
        HideAllPromptsImmediately();

        if (ownsInteractAction &&
            interactAction != null)
        {
            interactAction.action.Disable();
        }

        ownsInteractAction = false;
    }
}
