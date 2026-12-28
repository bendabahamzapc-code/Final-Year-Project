
using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PNJDialogue : MonoBehaviour
{
    public enum Speaker
    {
        NPC,
        Player
    }

    [Serializable]
    public class DialogueLine
    {
        public Speaker speaker = Speaker.NPC;

        [TextArea(3, 8)]
        public string text;

        public Sprite portrait;
    }

    [Header("Character")]
    [SerializeField] private SpriteRenderer characterRenderer;
    [SerializeField] private Sprite characterSprite;
    [SerializeField] private Sprite defaultPortrait;

    [Header("Interaction Range")]
    [SerializeField, Min(0.1f)]
    private float dialogueRange = 2f;

    [SerializeField] private Transform interactionPoint;

    [Header("Interaction Prompt")]
    [SerializeField] private GameObject promptObject;
    [SerializeField] private Animator promptAnimator;

    [SerializeField]
    private string promptIdleState = "Base Layer.Prompt_Idle";

    [SerializeField]
    private string promptEndState = "Base Layer.Prompt_End";

    [Header("Dialogue Audio")]
    [SerializeField] private AudioClip dialogueVoice;

    [Header("Dialogue Settings")]
    [SerializeField, Min(1)]
    private int maxCharactersPerBubble = 120;

    [Header("Dialogues")]
    [SerializeField] private DialogueLine[] dialogues;

    public static readonly List<PNJDialogue> ActiveNPCs =
        new List<PNJDialogue>();

    public DialogueLine[] Dialogues => dialogues;
    public Sprite DefaultPortrait => defaultPortrait;
    public AudioClip DialogueVoice => dialogueVoice;

    public int MaxCharactersPerBubble =>
        Mathf.Max(1, maxCharactersPerBubble);

    public Vector3 InteractionPosition =>
        interactionPoint != null
        ? interactionPoint.position
        : transform.position;

    public bool HasDialogue =>
        dialogues != null &&
        dialogues.Length > 0 &&
        AreDialoguesValid();

    private bool promptRequested;
    private bool promptEnding;

    private void Awake()
    {
        if (characterRenderer == null)
            characterRenderer = GetComponent<SpriteRenderer>();

        if (characterRenderer != null &&
            characterSprite != null)
        {
            characterRenderer.sprite = characterSprite;
        }

        if (promptObject == gameObject)
        {
            Debug.LogWarning(
                "PNJDialogue: Prompt Object must be a child.",
                this
            );

            promptObject = null;
        }

        if (promptAnimator == null && promptObject != null)
        {
            promptAnimator =
                promptObject.GetComponentInChildren<Animator>(true);
        }

        if (promptAnimator != null)
        {
            promptAnimator.updateMode =
                AnimatorUpdateMode.Normal;

            promptAnimator.cullingMode =
                AnimatorCullingMode.AlwaysAnimate;
        }

        HidePromptImmediately();

        // Verifie les dialogues au lancement du jeu.
        ValidateDialogueLengths();
    }

    private void OnEnable()
    {
        if (!ActiveNPCs.Contains(this))
            ActiveNPCs.Add(this);
    }

    private void OnDisable()
    {
        ActiveNPCs.Remove(this);

        HidePromptImmediately();
    }

    // =====================================================
    // DIALOGUE CHARACTER LIMIT
    // =====================================================

    public bool AreDialoguesValid()
    {
        if (dialogues == null)
            return true;

        foreach (DialogueLine line in dialogues)
        {
            if (line == null || line.text == null)
                continue;

            if (line.text.Length > MaxCharactersPerBubble)
                return false;
        }

        return true;
    }

    private void ValidateDialogueLengths()
    {
        if (dialogues == null)
            return;

        for (int i = 0; i < dialogues.Length; i++)
        {
            DialogueLine line = dialogues[i];

            if (line == null || line.text == null)
                continue;

            int characterCount = line.text.Length;

            if (characterCount > MaxCharactersPerBubble)
            {
                Debug.LogWarning(
                    "PNJDialogue: " + gameObject.name +
                    " - Dialogue " + i +
                    " exceeds the character limit. (" +
                    characterCount + "/" +
                    MaxCharactersPerBubble + ")",
                    this
                );
            }
        }
    }

    // =====================================================
    // INTERACTION RANGE - UPPER 180 DEGREES
    // =====================================================

    public bool IsPlayerInRange(Vector3 playerPosition)
    {
        if (!HasDialogue)
            return false;

        Vector2 direction =
            playerPosition - InteractionPosition;

        // Ignore le joueur s'il se trouve en dessous
        // du point d'interaction du PNJ.
        if (direction.y < 0f)
            return false;

        // Detection dans le demi-cercle superieur.
        return direction.sqrMagnitude <=
            dialogueRange * dialogueRange;
    }

    public void SetPromptVisible(bool visible)
    {
        if (promptObject == null)
            return;

        if (promptRequested == visible)
            return;

        promptRequested = visible;

        if (visible)
        {
            ShowPrompt();
        }
        else
        {
            PlayPromptEnd();
        }
    }

    private void ShowPrompt()
    {
        promptEnding = false;

        promptObject.SetActive(true);

        if (promptAnimator == null)
            return;

        if (promptAnimator.runtimeAnimatorController == null)
            return;

        int idleHash =
            Animator.StringToHash(promptIdleState);

        if (promptAnimator.HasState(0, idleHash))
        {
            promptAnimator.Play(idleHash, 0, 0f);
            promptAnimator.Update(0f);
        }
    }

    private void PlayPromptEnd()
    {
        if (!promptObject.activeSelf)
            return;

        if (promptAnimator == null ||
            !promptAnimator.isActiveAndEnabled ||
            promptAnimator.runtimeAnimatorController == null)
        {
            HidePromptImmediately();
            return;
        }

        int endHash =
            Animator.StringToHash(promptEndState);

        if (!promptAnimator.HasState(0, endHash))
        {
            HidePromptImmediately();
            return;
        }

        promptEnding = true;

        promptAnimator.Play(endHash, 0, 0f);
        promptAnimator.Update(0f);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (!promptEnding)
            return;

        if (promptAnimator == null ||
            !promptAnimator.isActiveAndEnabled)
        {
            HidePromptImmediately();
            return;
        }

        AnimatorStateInfo state =
            promptAnimator.GetCurrentAnimatorStateInfo(0);

        int endHash =
            Animator.StringToHash(promptEndState);

        if (state.fullPathHash != endHash ||
            state.normalizedTime >= 1f)
        {
            HidePromptImmediately();
        }
    }

    public void HidePromptImmediately()
    {
        promptRequested = false;
        promptEnding = false;

        if (promptObject != null &&
            promptObject != gameObject)
        {
            promptObject.SetActive(false);
        }
    }

    // =====================================================
    // INTERACTION RANGE GIZMO - 180 DEGREES
    // =====================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 center = InteractionPosition;

        int segments = 32;

        Vector3 previousPoint =
            center + Vector3.right * dialogueRange;

        for (int i = 1; i <= segments; i++)
        {
            float angle =
                (float)i / segments * Mathf.PI;

            Vector3 nextPoint = center + new Vector3(
                Mathf.Cos(angle) * dialogueRange,
                Mathf.Sin(angle) * dialogueRange,
                0f
            );

            Gizmos.DrawLine(previousPoint, nextPoint);

            previousPoint = nextPoint;
        }

        // Ferme la base du demi-cercle.
        Gizmos.DrawLine(
            center + Vector3.left * dialogueRange,
            center + Vector3.right * dialogueRange
        );
    }
}
