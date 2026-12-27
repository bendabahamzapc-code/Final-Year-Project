
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [Header("Damage Settings")]
    [SerializeField] private float invincibilityTimeAfterHit = 1f;
    [Header("Knockback")]
    [SerializeField] private float knockbackForceX = 8f;
    [SerializeField] private float knockbackForceY = 4f;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float knockbackDecelerationTime = 0f;
    [Header("Invincibility Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float blinkInterval = 0.1f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color invincibleColor = new Color(1f, 1f, 1f, 0.35f);
    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverScreen;
    [Header("Invincibility Collision")]
    [SerializeField] private Collider2D playerCollider;
    [SerializeField] private string enemyTag = "enemi";

    [Header("Damage Camera Shake")]
    [SerializeField] private CameraScreenController cameraController;

    private readonly HashSet<(Collider2D player, Collider2D enemy)> ignoredEnemyColliders =
        new HashSet<(Collider2D player, Collider2D enemy)>();
    private int currentHealth;
    private bool isDead;
    private bool isInvincible;
    private float invincibilityTimer;
    private bool isKnockedBack;
    private float knockbackTimer;
    private float knockbackDecelerationTimer;
    private float knockbackDecelerationRate;
    private float blinkTimer;
    private bool blinkState;
    private Rigidbody2D rb;
    private PlayerSFXController playerSFX;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public bool IsKnockedBack => isKnockedBack;
    public event Action<int, int> OnHealthChanged;

    // Hazard respawn
    private bool hazardRespawnProtection;
    public void SetHazardRespawnProtection(bool active)
    {
        hazardRespawnProtection = active;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerSFX = GetComponent<PlayerSFXController>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (playerCollider == null) playerCollider = GetComponent<Collider2D>();

        FindCameraController();
    }
    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        if (spriteRenderer != null) spriteRenderer.color = normalColor;
        if (gameOverScreen != null) gameOverScreen.SetActive(false);
        Time.timeScale = 1f;
    }
    private void Update()
    {
        UpdateInvincibilityTimer();
    }
    private void FixedUpdate()
    {
        UpdateKnockbackTimer();

        if (isInvincible)
            SetEnemyCollisionIgnored(true);
    }
    private void UpdateInvincibilityTimer()
    {
        if (!isInvincible) return;
        invincibilityTimer -= Time.deltaTime;
        UpdateBlinkVisual();
        if (invincibilityTimer <= 0f) EndInvincibility();
    }
    private void UpdateBlinkVisual()
    {
        if (spriteRenderer == null) return;
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f)
        {
            blinkState = !blinkState;
            blinkTimer = blinkInterval;
            spriteRenderer.color = blinkState ? invincibleColor : normalColor;
        }
    }
    private void EndInvincibility()
    {
        isInvincible = false;
        blinkTimer = 0f;
        blinkState = false;
        SetEnemyCollisionIgnored(false);
        if (spriteRenderer != null) spriteRenderer.color = normalColor;
    }
    private void UpdateKnockbackTimer()
    {
        if (!isKnockedBack) return;

        if (hazardRespawnProtection || isDead || rb == null)
        {
            isKnockedBack = false;
            knockbackTimer = 0f;
            knockbackDecelerationTimer = 0f;
            knockbackDecelerationRate = 0f;
            return;
        }

        // Independent knockback deceleration.
        if (knockbackDecelerationTimer > 0f)
        {
            knockbackDecelerationTimer -= Time.fixedDeltaTime;

            float horizontalSpeed = Mathf.MoveTowards(
                rb.linearVelocity.x,
                0f,
                knockbackDecelerationRate * Time.fixedDeltaTime
            );

            rb.linearVelocity = new Vector2(horizontalSpeed, rb.linearVelocity.y);

            if (knockbackDecelerationTimer <= 0f)
                FinishKnockback();

            return;
        }

        knockbackTimer -= Time.fixedDeltaTime;

        if (knockbackTimer <= 0f)
        {
            if (knockbackDecelerationTime <= 0f)
            {
                FinishKnockback();
                return;
            }

            knockbackDecelerationTimer = knockbackDecelerationTime;
            knockbackDecelerationRate =
                Mathf.Abs(rb.linearVelocity.x) / knockbackDecelerationTime;
        }
    }
    private void FinishKnockback()
    {
        if (rb != null)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        isKnockedBack = false;
        knockbackTimer = 0f;
        knockbackDecelerationTimer = 0f;
        knockbackDecelerationRate = 0f;
    }

    // =====================================================
    // CHECKPOINT HEALING
    // =====================================================

    public void HealToFull()
    {
        if (isDead) return;

        if (currentHealth >= maxHealth) return;

        currentHealth = maxHealth;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int damageAmount)
    {
        if (hazardRespawnProtection) return;
        if (isDead) return;
        if (isInvincible) return;
        if (damageAmount <= 0) return;
        currentHealth -= damageAmount;

        // Camera shake uniquement pour les degats classiques.
        PlayDamageCameraShake();

        if (playerSFX != null) playerSFX.PlayDamage();
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Die();
            return;
        }
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        StartInvincibility();
    }
    public void TakeDamage(int damageAmount, Vector2 damageSourcePosition)
    {
        if (hazardRespawnProtection) return;
        if (isDead) return;
        if (isInvincible) return;
        if (damageAmount <= 0) return;
        currentHealth -= damageAmount;

        // Camera shake uniquement pour les degats classiques.
        PlayDamageCameraShake();

        if (playerSFX != null) playerSFX.PlayDamage();
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Die();
            return;
        }
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        ApplyKnockback(damageSourcePosition);
        StartInvincibility();
    }

    // Hazard damage ignores normal invincibility.
    public void TakeHazardDamage(int damageAmount, Vector2 damageSourcePosition)
    {
        if (hazardRespawnProtection) return;
        if (isDead) return;
        if (damageAmount <= 0) return;

        currentHealth -= damageAmount;

        // Les pics ne declenchent aucun camera shake.
        // Annule egalement un shake precedent encore actif.
        StopDamageCameraShake();

        if (playerSFX != null)
            playerSFX.PlayDamage();

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            Die();
            return;
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        ApplyKnockback(damageSourcePosition);

        if (!isInvincible)
        {
            StartInvincibility();
        }
        else
        {
            invincibilityTimer = invincibilityTimeAfterHit;
            blinkTimer = 0f;
            blinkState = false;
        }
    }

    // =====================================================
    // DAMAGE CAMERA SHAKE
    // =====================================================

    private void FindCameraController()
    {
        if (cameraController != null)
            return;

        Camera mainCamera = Camera.main;

        if (mainCamera != null)
        {
            cameraController =
                mainCamera.GetComponentInParent<CameraScreenController>();
        }
    }

    private void PlayDamageCameraShake()
    {
        FindCameraController();

        if (cameraController != null)
        {
            cameraController.PlayDamageShake();
        }
    }

    private void StopDamageCameraShake()
    {
        FindCameraController();

        if (cameraController != null)
        {
            cameraController.StopDamageShake();
        }
    }

    private void ApplyKnockback(Vector2 damageSourcePosition)
    {
        if (rb == null) return;
        float direction = transform.position.x >= damageSourcePosition.x ? 1f : -1f;
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(new Vector2(direction * knockbackForceX, knockbackForceY), ForceMode2D.Impulse);
        isKnockedBack = true;
        knockbackTimer = knockbackDuration;
        knockbackDecelerationTimer = 0f;
        knockbackDecelerationRate = 0f;
    }
    private void StartInvincibility()
    {
        isInvincible = true;
        invincibilityTimer = invincibilityTimeAfterHit;
        blinkTimer = 0f;
        blinkState = false;
        SetEnemyCollisionIgnored(true);
    }
    private void SetEnemyCollisionIgnored(bool ignore)
    {
        if (ignore)
        {
            Collider2D[] playerColliders = GetComponentsInChildren<Collider2D>();
            GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);

            foreach (GameObject enemy in enemies)
            {
                Collider2D[] enemyColliders = enemy.GetComponentsInChildren<Collider2D>();

                foreach (Collider2D enemyCollider in enemyColliders)
                {
                    if (!IsPhysicalCollider(enemyCollider)) continue;

                    IgnoreEnemyCollider(playerCollider, enemyCollider);

                    foreach (Collider2D ownCollider in playerColliders)
                    {
                        if (ownCollider == playerCollider) continue;
                        if (rb == null || ownCollider.attachedRigidbody != rb) continue;

                        IgnoreEnemyCollider(ownCollider, enemyCollider);
                    }
                }
            }
        }
        else
        {
            foreach (var pair in ignoredEnemyColliders)
            {
                if (pair.player == null || pair.enemy == null) continue;
                if (!pair.player.isActiveAndEnabled || !pair.enemy.isActiveAndEnabled) continue;

                Physics2D.IgnoreCollision(pair.player, pair.enemy, false);
            }

            ignoredEnemyColliders.Clear();
        }
    }
    private bool IsPhysicalCollider(Collider2D collider)
    {
        return collider != null &&
            collider.isActiveAndEnabled &&
            !collider.isTrigger;
    }
    private void IgnoreEnemyCollider(Collider2D ownCollider, Collider2D enemyCollider)
    {
        if (!IsPhysicalCollider(ownCollider)) return;
        if (!IsPhysicalCollider(enemyCollider)) return;
        if (ownCollider == enemyCollider) return;

        if (!Physics2D.GetIgnoreCollision(ownCollider, enemyCollider))
        {
            Physics2D.IgnoreCollision(ownCollider, enemyCollider, true);
            ignoredEnemyColliders.Add((ownCollider, enemyCollider));
        }
    }
    private void OnDisable()
    {
        SetEnemyCollisionIgnored(false);
    }
    private void OnDestroy()
    {
        SetEnemyCollisionIgnored(false);
    }
    private void Die()
    {
        isDead = true;
        EndInvincibility();
        Time.timeScale = 0f;
        if (gameOverScreen != null) gameOverScreen.SetActive(true);
    }
    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
    private void OnValidate()
    {
        if (maxHealth < 1) maxHealth = 1;
        if (invincibilityTimeAfterHit < 0f) invincibilityTimeAfterHit = 0f;
        if (knockbackForceX < 0f) knockbackForceX = 0f;
        if (knockbackForceY < 0f) knockbackForceY = 0f;
        if (knockbackDuration < 0f) knockbackDuration = 0f;
        if (knockbackDecelerationTime < 0f) knockbackDecelerationTime = 0f;
        if (blinkInterval <= 0.01f) blinkInterval = 0.01f;
    }
}
