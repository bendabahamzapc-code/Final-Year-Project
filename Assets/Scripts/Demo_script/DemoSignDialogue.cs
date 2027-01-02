using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-160)]
public class DemoSignDialogue : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private InputActionReference interactAction;

    [Header("Passage Requirements")]
    [SerializeField] private bool requireThreeCups = true;

    [Header("Sign Dialogue Versions")]
    [SerializeField] private PNJDialogue defaultSign;
    [SerializeField] private PNJDialogue completedSign;

    [Header("Secret Passage")]
    [Tooltip("Tilemap or GameObject blocking the passage.")]
    [SerializeField] private GameObject passageBlocker;

    [Header("Passage Opening Camera Shake")]
    [SerializeField] private CameraScreenController cameraController;
    [SerializeField] private bool shakeOnOpening = true;

    [Header("Passage Opening SFX")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openingSFX;

    [SerializeField, Range(0f, 1f)]
    private float openingVolume = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private PlayerHealth playerHealth;
    private PNJDialogue activeSign;

    private bool passageOpened;

    private bool watchingCompletedDialogue;

    private int dialogueRequestFrame = -1;

    public bool IsPassageOpen => passageOpened;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<Player>();
        }

        if (player != null)
        {
            playerHealth =
                player.GetComponent<PlayerHealth>();
        }

        if (dialogueManager == null)
        {
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (cameraController == null)
        {
            cameraController =
                FindFirstObjectByType<CameraScreenController>();
        }

        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        passageOpened = false;
        watchingCompletedDialogue = false;

        passageBlocker.SetActive(true);

        ActivateSign(defaultSign);
    }

    private void Start()
    {
        RefreshSignDialogue();
    }

    private bool ValidateReferences()
    {
        if (player == null ||
            dialogueManager == null ||
            dialoguePanel == null ||
            interactAction == null ||
            interactAction.action == null ||
            defaultSign == null ||
            passageBlocker == null)
        {
            Debug.LogError(
                "DemoSignDialogue: Missing references.",
                this
            );

            return false;
        }

        // La deuxieme pancarte est obligatoire
        // uniquement si les trois coupes sont requises.
        if (requireThreeCups && completedSign == null)
        {
            Debug.LogError(
                "DemoSignDialogue: Completed Sign is required.",
                this
            );

            return false;
        }

        if (completedSign != null)
        {
            if (defaultSign == completedSign ||
                defaultSign.gameObject == completedSign.gameObject)
            {
                Debug.LogError(
                    "DemoSignDialogue: Assign two distinct signs.",
                    this
                );

                return false;
            }

            if (transform.IsChildOf(defaultSign.transform) ||
                transform.IsChildOf(completedSign.transform))
            {
                Debug.LogError(
                    "DemoSignDialogue must be outside both sign objects.",
                    this
                );

                return false;
            }

            if (defaultSign.transform.IsChildOf(
                    completedSign.transform) ||
                completedSign.transform.IsChildOf(
                    defaultSign.transform))
            {
                Debug.LogError(
                    "DemoSignDialogue: Both signs must be independent.",
                    this
                );

                return false;
            }
        }

        if (transform.IsChildOf(passageBlocker.transform) ||
            player.transform.IsChildOf(passageBlocker.transform) ||
            defaultSign.transform.IsChildOf(passageBlocker.transform) ||
            dialogueManager.transform.IsChildOf(passageBlocker.transform) ||
            dialoguePanel.transform.IsChildOf(passageBlocker.transform) ||
            (completedSign != null &&
             completedSign.transform.IsChildOf(passageBlocker.transform)))
        {
            Debug.LogError(
                "DemoSignDialogue: Passage blocker must be an independent object.",
                this
            );

            return false;
        }

        return true;
    }

    // =====================================================
    // PASSAGE REQUIREMENTS
    // =====================================================

    private bool ArePassageRequirementsMet()
    {
        // Aucune verification des sauvegardes
        // lorsque les coupes ne sont pas requises.
        if (!requireThreeCups)
            return true;

        return DemoSaveSelection.HasAllThreeCups();
    }

    private PNJDialogue GetOpeningSign()
    {
        return requireThreeCups
            ? completedSign
            : defaultSign;
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        dialogueRequestFrame = -1;

        if (player == null ||
            dialogueManager == null ||
            !dialogueManager.isActiveAndEnabled)
        {
            watchingCompletedDialogue = false;
            return;
        }

        if (playerHealth != null &&
            playerHealth.IsDead)
        {
            watchingCompletedDialogue = false;
            return;
        }

        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked)
        {
            watchingCompletedDialogue = false;
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        // Ne change jamais de pancarte
        // pendant une conversation.
        if (dialogueManager.IsDialogueActive ||
            watchingCompletedDialogue)
        {
            return;
        }

        if (activeSign == null)
            return;

        if (!activeSign.IsPlayerInRange(
                player.transform.position))
        {
            return;
        }

        if (!interactAction.action.WasPressedThisFrame())
            return;

        // Verifie les conditions juste avant
        // l'ouverture du dialogue.
        RefreshSignDialogue();

        if (passageOpened ||
            activeSign != GetOpeningSign())
        {
            return;
        }

        // Verifie que le joueur parle bien
        // a cette pancarte et non a un autre PNJ.
        if (FindNearestNPC() != GetOpeningSign())
            return;

        // DialogueManager s'execute juste apres
        // ce script et ouvre la conversation.
        dialogueRequestFrame = Time.frameCount;
    }

    // =====================================================
    // DIALOGUE END DETECTION
    // =====================================================

    private void LateUpdate()
    {
        if (dialogueManager == null ||
            !dialogueManager.isActiveAndEnabled ||
            dialoguePanel == null)
        {
            watchingCompletedDialogue = false;
            return;
        }

        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked ||
            (playerHealth != null && playerHealth.IsDead))
        {
            watchingCompletedDialogue = false;
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        // Confirme que le dialogue a reellement
        // ete ouvert par DialogueManager.
        if (dialogueRequestFrame == Time.frameCount &&
            dialogueManager.IsDialogueActive &&
            dialoguePanel.activeSelf &&
            !passageOpened)
        {
            watchingCompletedDialogue = true;

            if (showDebugLogs)
            {
                Debug.Log(
                    "Demo Sign: Opening dialogue started.",
                    this
                );
            }
        }

        if (!watchingCompletedDialogue)
            return;

        if (activeSign == null ||
            !activeSign.isActiveAndEnabled)
        {
            watchingCompletedDialogue = false;
            return;
        }

        // Si le dialogue a ete annule brutalement,
        // le passage reste ferme.
        if (!dialogueManager.IsDialogueActive)
        {
            watchingCompletedDialogue = false;
            return;
        }

        // Attend la fin du mouvement de fermeture
        // de la boite de dialogue.
        //
        // Le DialogueManager masque le panel
        // avant de restituer les commandes.
        if (!dialoguePanel.activeSelf)
        {
            watchingCompletedDialogue = false;

            OpenPassage();
        }
    }

    // =====================================================
    // SELECT SIGN DIALOGUE
    // =====================================================

    private void RefreshSignDialogue()
    {
        // Une seule pancarte est necessaire
        // si aucune coupe n'est requise.
        if (!requireThreeCups)
        {
            if (activeSign != defaultSign)
            {
                ActivateSign(defaultSign);
            }

            return;
        }

        bool allCupsCollected =
            ArePassageRequirementsMet();

        PNJDialogue desiredSign =
            allCupsCollected
                ? completedSign
                : defaultSign;

        if (activeSign != desiredSign)
        {
            ActivateSign(desiredSign);
        }
    }

    private void ActivateSign(PNJDialogue sign)
    {
        if (sign == null)
            return;

        if (defaultSign != null)
        {
            defaultSign.gameObject.SetActive(
                sign == defaultSign
            );
        }

        if (completedSign != null)
        {
            completedSign.gameObject.SetActive(
                sign == completedSign
            );
        }

        activeSign = sign;
    }

    // =====================================================
    // NEAREST NPC
    // =====================================================

    private PNJDialogue FindNearestNPC()
    {
        PNJDialogue nearestNPC = null;

        float closestDistance = float.MaxValue;

        foreach (PNJDialogue npc in PNJDialogue.ActiveNPCs)
        {
            if (npc == null ||
                !npc.isActiveAndEnabled)
            {
                continue;
            }

            if (!npc.IsPlayerInRange(
                    player.transform.position))
            {
                continue;
            }

            float distance = Vector2.Distance(
                player.transform.position,
                npc.InteractionPosition
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearestNPC = npc;
            }
        }

        return nearestNPC;
    }

    // =====================================================
    // OPEN SECRET PASSAGE
    // =====================================================

    private void OpenPassage()
    {
        if (passageOpened ||
            passageBlocker == null)
        {
            return;
        }

        if (!ArePassageRequirementsMet())
            return;

        passageOpened = true;

        // Supprime uniquement les blocs
        // qui ferment le passage.
        passageBlocker.SetActive(false);

        Physics2D.SyncTransforms();

        PlayOpeningSFX();

        PlayOpeningCameraShake();

        if (showDebugLogs)
        {
            Debug.Log(
                "Demo Sign: Secret passage opened.",
                this
            );
        }
    }

    // =====================================================
    // CAMERA SHAKE
    // =====================================================

    private void PlayOpeningCameraShake()
    {
        if (!shakeOnOpening ||
            cameraController == null)
        {
            return;
        }

        cameraController.PlayDamageShake();
    }

    // =====================================================
    // AUDIO
    // =====================================================

    private void PlayOpeningSFX()
    {
        if (audioSource == null ||
            openingSFX == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            openingSFX,
            openingVolume
        );
    }
}