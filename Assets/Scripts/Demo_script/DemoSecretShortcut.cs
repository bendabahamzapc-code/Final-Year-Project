using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-300)]
public class DemoSecretShortcut : MonoBehaviour
{
    [Header("Shortcut")]
    [Tooltip("Parent containing the sign and the teleport trigger.")]
    [SerializeField] private GameObject shortcutRoot;

    [Header("Passage")]
    [SerializeField] private GameObject passageBlocker;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    public bool IsShortcutUnlocked { get; private set; }

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        // Masque la pancarte et le TP avant
        // de verifier la sauvegarde active.
        shortcutRoot.SetActive(false);

        // Le passage reste ferme par defaut.
        passageBlocker.SetActive(true);

        IsShortcutUnlocked = false;
    }

    private void Start()
    {
        RefreshShortcut();
    }

    private bool ValidateReferences()
    {
        if (shortcutRoot == null ||
            passageBlocker == null)
        {
            Debug.LogError(
                "DemoSecretShortcut: Missing references.",
                this
            );

            return false;
        }

        // Le controleur doit rester actif
        // meme lorsque le raccourci est masque.
        if (transform.IsChildOf(shortcutRoot.transform))
        {
            Debug.LogError(
                "DemoSecretShortcut: Controller must be outside Shortcut Root.",
                this
            );

            return false;
        }

        // Le sol doit rester independant
        // de la pancarte et du teleporteur.
        if (passageBlocker.transform.IsChildOf(
                shortcutRoot.transform) ||
            shortcutRoot.transform.IsChildOf(
                passageBlocker.transform) ||
            transform.IsChildOf(
                passageBlocker.transform))
        {
            Debug.LogError(
                "DemoSecretShortcut: Passage Blocker must be independent.",
                this
            );

            return false;
        }

        return true;
    }

    // =====================================================
    // SHORTCUT UNLOCK
    // =====================================================

    private void RefreshShortcut()
    {
        int slot = DemoSaveSelection.CurrentSlot;

        bool validSlot =
            slot == 1 || slot == 2;

        // Reutilise la donnee enregistree
        // lors de l'obtention du coeur immortel.
        IsShortcutUnlocked =
            validSlot &&
            DemoSaveSelection.IsDeathCounterUnlocked(slot);

        // Active uniquement la pancarte
        // et le teleporteur.
        shortcutRoot.SetActive(
            IsShortcutUnlocked
        );

        // Le passage ne s'ouvre pas automatiquement.
        // DemoSignDialogue s'en chargera lorsque
        // le joueur aura termine le dialogue.

        if (showDebugLogs)
        {
            Debug.Log(
                "Demo Shortcut" +
                " | Save Slot: " + slot +
                " | Unlocked: " + IsShortcutUnlocked,
                this
            );
        }
    }
}