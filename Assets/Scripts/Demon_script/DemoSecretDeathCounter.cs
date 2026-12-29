using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerHazardRespawn))]
[RequireComponent(typeof(DemoImmortalHeart))]
public class DemoSecretDeathCounter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerHazardRespawn hazardRespawn;
    [SerializeField] private DemoImmortalHeart immortalHeart;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private bool wasRespawning;
    private bool wasDead;

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth =
                GetComponent<PlayerHealth>();
        }

        if (hazardRespawn == null)
        {
            hazardRespawn =
                GetComponent<PlayerHazardRespawn>();
        }

        if (immortalHeart == null)
        {
            immortalHeart =
                GetComponent<DemoImmortalHeart>();
        }
    }

    private void OnEnable()
    {
        wasRespawning =
            hazardRespawn != null &&
            hazardRespawn.IsRespawning;

        wasDead =
            playerHealth != null &&
            playerHealth.IsDead;
    }

    // =====================================================
    // DEATH DETECTION
    // =====================================================

    private void LateUpdate()
    {
        bool isRespawning =
            hazardRespawn != null &&
            hazardRespawn.IsRespawning;

        bool isDead =
            playerHealth != null &&
            playerHealth.IsDead;

        // Detecte uniquement le commencement
        // d'une nouvelle sequence de respawn.
        bool newRespawn =
            isRespawning && !wasRespawning;

        // Detecte egalement les Game Over
        // avant l'obtention du coeur immortel.
        bool newDeath =
            isDead && !wasDead;

        wasRespawning = isRespawning;
        wasDead = isDead;

        if (!DemoSaveSelection.IsInSecretScene)
            return;

        if (newRespawn || newDeath)
        {
            RegisterDeath();
        }
    }

    private void RegisterDeath()
    {
        if (!DemoSaveSelection.RegisterSecretDeath())
            return;

        if (showDebugLogs)
        {
            int slot =
                DemoSaveSelection.SecretSlot;

            Debug.Log(
                "Demo - Save " + slot +
                " | Total Deaths: " +
                DemoSaveSelection.GetDeathCount(slot),
                this
            );
        }
    }

    // =====================================================
    // HEART COLLECTED
    // =====================================================

    public void OnImmortalHeartCollected()
    {
        if (immortalHeart == null ||
            !immortalHeart.IsImmortal)
        {
            return;
        }

        if (!DemoSaveSelection.IsInSecretScene)
            return;

        // Debloque definitivement l'affichage
        // pour cette sauvegarde uniquement.
        if (!DemoSaveSelection.UnlockDeathCounter())
        {
            Debug.LogWarning(
                "Demo: Unable to unlock death counter. " +
                "No valid save slot detected.",
                this
            );

            return;
        }

        if (showDebugLogs)
        {
            int slot =
                DemoSaveSelection.SecretSlot;

            Debug.Log(
                "Demo - Death counter unlocked for Save " +
                slot +
                " | Deaths: " +
                DemoSaveSelection.GetDeathCount(slot),
                this
            );
        }
    }
}