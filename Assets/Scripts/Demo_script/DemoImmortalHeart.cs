using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth))]
public class DemoImmortalHeart : MonoBehaviour
{
    [Header("Secret Scene")]
    [SerializeField] private string secretSceneName;

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Normal Health HUD")]
    [SerializeField] private GameObject normalHealthContainer;

    [Header("Immortal Heart HUD")]
    [SerializeField] private GameObject immortalHeartObject;
    [SerializeField] private Animator immortalHeartAnimator;

    [Header("Heart Animations")]
    [SerializeField] private string idleStateName =
        "Base Layer.ImmortalHeart_Idle";

    [SerializeField] private string damageStateName =
        "Base Layer.ImmortalHeart_Damage";

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private bool immortalHeartActive;
    private bool normalHUDWasActive;
    private bool hudReady;

    private int previousHealth;

    public bool IsImmortal =>
        immortalHeartActive &&
        isActiveAndEnabled &&
        IsInSecretScene();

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

        if (immortalHeartAnimator == null &&
            immortalHeartObject != null)
        {
            immortalHeartAnimator =
                immortalHeartObject
                    .GetComponentInChildren<Animator>(true);
        }

        hudReady = ValidateHUD();

        if (!hudReady)
            return;

        immortalHeartAnimator.updateMode =
            AnimatorUpdateMode.Normal;

        immortalHeartAnimator.cullingMode =
            AnimatorCullingMode.AlwaysAnimate;

        immortalHeartObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (playerHealth == null)
            return;

        previousHealth =
            playerHealth.CurrentHealth;

        playerHealth.OnHealthChanged +=
            OnHealthChanged;
    }

    private bool ValidateHUD()
    {
        if (normalHealthContainer == null ||
            immortalHeartObject == null ||
            immortalHeartAnimator == null ||
            immortalHeartAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "DemoImmortalHeart: Missing HUD references.",
                this
            );

            return false;
        }

        if (normalHealthContainer == immortalHeartObject ||
            immortalHeartObject.transform.IsChildOf(
                normalHealthContainer.transform) ||
            normalHealthContainer.transform.IsChildOf(
                immortalHeartObject.transform))
        {
            Debug.LogError(
                "DemoImmortalHeart: Both HUD objects must be independent.",
                this
            );

            return false;
        }

        if (transform.IsChildOf(normalHealthContainer.transform) ||
            transform.IsChildOf(immortalHeartObject.transform))
        {
            Debug.LogError(
                "DemoImmortalHeart: Invalid HUD hierarchy.",
                this
            );

            return false;
        }

        return true;
    }

    // =====================================================
    // SCENE PROTECTION
    // =====================================================

    private bool IsInSecretScene()
    {
        return
            !string.IsNullOrWhiteSpace(secretSceneName) &&
            SceneManager.GetActiveScene().name ==
                secretSceneName &&
            gameObject.scene ==
                SceneManager.GetActiveScene();
    }

    // =====================================================
    // IMMORTAL HEART ACTIVATION
    // =====================================================

    public bool ActivateHeart()
    {
        if (!isActiveAndEnabled ||
            immortalHeartActive ||
            !IsInSecretScene() ||
            !hudReady)
        {
            return false;
        }

        if (playerHealth == null ||
            playerHealth.IsDead ||
            playerHealth.CurrentHealth <= 0)
        {
            return false;
        }

        PlayerHazardRespawn respawn =
            GetComponent<PlayerHazardRespawn>();

        if (respawn != null &&
            respawn.IsRespawning)
        {
            return false;
        }

        if (playerHealth.MaxHealth < 2)
        {
            Debug.LogError(
                "DemoImmortalHeart: At least 2 internal HP are required.",
                this
            );

            return false;
        }

        // Active l'immortalite.
        immortalHeartActive = true;

        // Restaure les PV internes.
        playerHealth.HealToFull();

        previousHealth =
            playerHealth.CurrentHealth;

        // Memorise l'etat du HUD classique.
        normalHUDWasActive =
            normalHealthContainer.activeSelf;

        // Masque les trois coeurs classiques.
        normalHealthContainer.SetActive(false);

        // Affiche le coeur immortel.
        immortalHeartObject.SetActive(true);

        PlayHeartAnimation(idleStateName);

        if (showDebugLogs)
        {
            Debug.Log(
                "Demo: Immortal heart activated.",
                this
            );
        }

        return true;
    }

    // =====================================================
    // DAMAGE SYSTEM
    // =====================================================

    public static bool ApplyDamage(
        PlayerHealth health,
        int damageAmount,
        Vector2 damageSourcePosition,
        bool isHazard
    )
    {
        if (health == null ||
            health.IsDead ||
            health.CurrentHealth <= 0 ||
            damageAmount <= 0)
        {
            return false;
        }

        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked ||
            Time.timeScale <= 0f)
        {
            return false;
        }

        PlayerHazardRespawn respawn =
            health.GetComponent<PlayerHazardRespawn>();

        if (respawn != null &&
            respawn.IsRespawning)
        {
            return false;
        }

        DemoImmortalHeart heart =
            health.GetComponent<DemoImmortalHeart>();

        bool immortal =
            heart != null &&
            heart.IsImmortal;

        int actualDamage = damageAmount;

        // Avec le coeur immortel, les PV internes
        // ne doivent jamais atteindre zero.
        if (immortal)
        {
            if (health.CurrentHealth <= 1)
            {
                health.HealToFull();
            }

            actualDamage = Mathf.Min(
                damageAmount,
                health.CurrentHealth - 1
            );

            if (actualDamage <= 0)
                return false;
        }

        int healthBeforeDamage =
            health.CurrentHealth;

        // Reutilise les degats habituels.
        if (isHazard)
        {
            health.TakeHazardDamage(
                actualDamage,
                damageSourcePosition
            );
        }
        else
        {
            health.TakeDamage(
                actualDamage,
                damageSourcePosition
            );
        }

        bool damageAccepted =
            health.CurrentHealth <
                healthBeforeDamage;

        // Le coeur immortel reste toujours intact.
        if (immortal &&
            damageAccepted &&
            !health.IsDead)
        {
            health.HealToFull();
        }

        return damageAccepted;
    }

    // =====================================================
    // HEALTH ANIMATION
    // =====================================================

    private void OnHealthChanged(
        int currentHealth,
        int maxHealth
    )
    {
        bool tookDamage =
            currentHealth < previousHealth;

        previousHealth = currentHealth;

        if (!IsImmortal)
            return;

        if (tookDamage)
        {
            PlayHeartAnimation(damageStateName);
        }
    }

    private void PlayHeartAnimation(
        string stateName
    )
    {
        if (immortalHeartAnimator == null ||
            !immortalHeartAnimator.isActiveAndEnabled ||
            immortalHeartAnimator.runtimeAnimatorController == null)
        {
            return;
        }

        int stateHash =
            Animator.StringToHash(stateName);

        if (!immortalHeartAnimator.HasState(
                0,
                stateHash))
        {
            Debug.LogWarning(
                "DemoImmortalHeart: Missing animation state: " +
                stateName,
                this
            );

            return;
        }

        immortalHeartAnimator.Play(
            stateHash,
            0,
            0f
        );
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -=
                OnHealthChanged;
        }

        if (!immortalHeartActive)
            return;

        immortalHeartActive = false;

        if (immortalHeartObject != null)
        {
            immortalHeartObject.SetActive(false);
        }

        if (normalHealthContainer != null)
        {
            normalHealthContainer.SetActive(
                normalHUDWasActive
            );
        }
    }
}