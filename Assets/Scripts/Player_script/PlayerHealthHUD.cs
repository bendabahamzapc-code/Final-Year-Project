
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Transform healthContainer;

    [Header("Heart Images")]
    [SerializeField] private Image healthIconPrefab;
    [SerializeField] private Sprite fullHealthSprite;
    [SerializeField] private Sprite emptyHealthSprite;

    [Header("Heart Animations")]
    [SerializeField] private string idleStateName = "Base Layer.HP_Idle";

    [SerializeField] private bool playLossAnimation = false;

    [SerializeField] private string lossStateName = "Base Layer.HP_Lost";

    private readonly List<Image> healthIcons = new List<Image>();

    private readonly List<Animator> healthAnimators =
        new List<Animator>();

    private readonly HashSet<int> losingHealthIcons =
        new HashSet<int>();

    private int previousHealth = -1;

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning("PlayerHealthHUD: No PlayerHealth found.");
            return;
        }

        if (healthIconPrefab == null || healthContainer == null)
        {
            Debug.LogWarning("PlayerHealthHUD: Missing HUD references.");
            return;
        }

        playerHealth.OnHealthChanged += UpdateHealthDisplay;

        CreateHealthIcons(playerHealth.MaxHealth);
        UpdateHealthDisplay(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    private void Update()
    {
        // Les animations de perte restent figees
        // pendant la pause et l'introduction du niveau.
        if (Time.timeScale <= 0f)
            return;

        UpdateLossAnimations();
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= UpdateHealthDisplay;
        }
    }

    private void CreateHealthIcons(int maxHealth)
    {
        ClearExistingIcons();

        for (int i = 0; i < maxHealth; i++)
        {
            Image newIcon = Instantiate(healthIconPrefab, healthContainer);
            healthIcons.Add(newIcon);

            Animator heartAnimator =
                newIcon.GetComponent<Animator>();

            healthAnimators.Add(heartAnimator);

            if (heartAnimator != null)
            {
                heartAnimator.updateMode = AnimatorUpdateMode.Normal;
                heartAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }
    }

    private void ClearExistingIcons()
    {
        for (int i = healthIcons.Count - 1; i >= 0; i--)
        {
            if (healthIcons[i] != null)
            {
                Destroy(healthIcons[i].gameObject);
            }
        }

        healthIcons.Clear();
        healthAnimators.Clear();
        losingHealthIcons.Clear();

        previousHealth = -1;
    }

    private void UpdateHealthDisplay(int currentHealth, int maxHealth)
    {
        if (healthIcons.Count != maxHealth)
        {
            CreateHealthIcons(maxHealth);
        }

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        bool initializing = previousHealth < 0;

        for (int i = 0; i < healthIcons.Count; i++)
        {
            bool isFull = i < currentHealth;
            bool wasFull = i < previousHealth;

            // En cas de mort, tous les PV deviennent vides.
            // Le Game Over fige immediatement le temps.
            if (currentHealth == 0)
            {
                ShowEmptyHealth(i);
                continue;
            }

            // Ne modifie que les PV dont l'etat a change.
            // Les autres continuent leur animation Idle.
            if (!initializing && isFull == wasFull)
            {
                continue;
            }

            if (isFull)
            {
                ShowFullHealth(i);
            }
            else
            {
                if (!initializing && wasFull &&
                    TryPlayLossAnimation(i))
                {
                    continue;
                }

                ShowEmptyHealth(i);
            }
        }

        previousHealth = currentHealth;
    }

    // =====================================================
    // FULL HEALTH
    // =====================================================

    private void ShowFullHealth(int index)
    {
        losingHealthIcons.Remove(index);

        Image icon = healthIcons[index];
        Animator heartAnimator = healthAnimators[index];

        if (icon == null)
            return;

        icon.sprite = fullHealthSprite;

        if (heartAnimator == null)
            return;

        if (heartAnimator.runtimeAnimatorController == null)
        {
            heartAnimator.enabled = false;
            return;
        }

        heartAnimator.enabled = true;

        int idleHash =
            Animator.StringToHash(idleStateName);

        if (heartAnimator.HasState(0, idleHash))
        {
            heartAnimator.Play(idleHash, 0, 0f);
        }
        else
        {
            // Conserve le sprite classique si
            // l'animation Idle n'est pas disponible.
            heartAnimator.enabled = false;
            icon.sprite = fullHealthSprite;
        }
    }

    // =====================================================
    // EMPTY HEALTH
    // =====================================================

    private void ShowEmptyHealth(int index)
    {
        losingHealthIcons.Remove(index);

        Image icon = healthIcons[index];
        Animator heartAnimator = healthAnimators[index];

        // Desactive l'Animator pour qu'il ne remplace
        // pas le sprite vide par un sprite de l'Idle.
        if (heartAnimator != null)
        {
            heartAnimator.enabled = false;
        }

        if (icon != null)
        {
            icon.sprite = emptyHealthSprite;
        }
    }

    // =====================================================
    // HEALTH LOSS ANIMATION
    // =====================================================

    private bool TryPlayLossAnimation(int index)
    {
        if (!playLossAnimation)
            return false;

        Animator heartAnimator = healthAnimators[index];

        if (heartAnimator == null ||
            heartAnimator.runtimeAnimatorController == null ||
            !heartAnimator.isActiveAndEnabled)
        {
            return false;
        }

        int lossHash =
            Animator.StringToHash(lossStateName);

        if (!heartAnimator.HasState(0, lossHash))
            return false;

        losingHealthIcons.Add(index);

        heartAnimator.Play(lossHash, 0, 0f);

        return true;
    }

    private void UpdateLossAnimations()
    {
        if (losingHealthIcons.Count == 0)
            return;

        int lossHash =
            Animator.StringToHash(lossStateName);

        for (int i = 0; i < healthIcons.Count; i++)
        {
            if (!losingHealthIcons.Contains(i))
                continue;

            Animator heartAnimator =
                healthAnimators[i];

            if (heartAnimator == null ||
                !heartAnimator.isActiveAndEnabled)
            {
                ShowEmptyHealth(i);
                continue;
            }

            AnimatorStateInfo state =
                heartAnimator.GetCurrentAnimatorStateInfo(0);

            // Attend que l'animation de perte soit terminee
            // avant d'afficher le sprite vide.
            if (state.fullPathHash == lossHash &&
                state.normalizedTime >= 1f)
            {
                ShowEmptyHealth(i);
            }
        }
    }
}
