using UnityEngine;

[RequireComponent(typeof(Player), typeof(Rigidbody2D))]
public class PlayerWalkAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private LineRenderer grappleLine;
    [SerializeField] private SpriteRenderer animatedSpriteRenderer;

    [Header("Facing Direction")]
    [Tooltip("Coche si les sprites originaux regardent vers la droite.")]
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Walk Detection")]
    [SerializeField, Min(0f)] private float minimumWalkSpeed = 0.1f;

    [Header("Damage Flash")]
    [Tooltip("Duree totale du clignotement, en secondes.")]
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.6f;
    [Tooltip("Temps entre deux changements de couleur.")]
    [SerializeField, Min(0.01f)] private float damageFlashInterval = 0.08f;
    [SerializeField] private Color damageFlashColor = Color.red;

    private bool wasKnockedBack;
    private bool damageFlashActive;
    private float damageFlashStartTime;
    private float previousAnimatorSpeed;
    private Color previousSpriteColor;
    private Sprite frozenDamageSprite;

    private int facingDirection = 1;
    private Player player;
    private Rigidbody2D rb;
    private PlayerHealth playerHealth;
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");

    private void Awake()
    {
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animatedSpriteRenderer == null && animator != null)
            animatedSpriteRenderer = animator.GetComponentInChildren<SpriteRenderer>(true);
    }

    private void Update()
    {
        if (animator == null || player == null || rb == null)
            return;

        bool grounded = player.IsGrounded();
        bool moving = Mathf.Abs(rb.linearVelocity.x) > minimumWalkSpeed;
        bool grappling = grappleLine != null && grappleLine.enabled;
        bool knockedBack = playerHealth != null && playerHealth.IsKnockedBack;

        // Pour ce test, le debut du knockback signale un impact.
        if (knockedBack && !wasKnockedBack)
            PlayDamageFlash();
        wasKnockedBack = knockedBack;

        animator.SetBool(IsWalking, grounded && moving && !grappling && !knockedBack);
    }

    private void LateUpdate()
    {
        UpdateDamageFlash();
        if (player == null || !player.isActiveAndEnabled || animatedSpriteRenderer == null)
            return;

        // Meme logique de direction que Player.cs.
        float input = GameInput.Instance != null ? GameInput.Instance.MoveHorizontal : 0f;

        if (input > 0f)
            facingDirection = 1;
        else if (input < 0f)
            facingDirection = -1;

        // Sans input, on conserve la derniere direction.
        animatedSpriteRenderer.flipX = spriteFacesRight
            ? facingDirection < 0
            : facingDirection > 0;
    }

    // Point d'entree reutilisable pour une future animation Hurt
    // ou un evenement de degats. Aucun appel externe requis pour le test.
    public void PlayDamageFlash()
    {
        if (!isActiveAndEnabled || animator == null || animatedSpriteRenderer == null || damageFlashDuration <= 0f)
            return;

        if (!damageFlashActive)
        {
            previousAnimatorSpeed = animator.speed;
            previousSpriteColor = animatedSpriteRenderer.color;
        }

        frozenDamageSprite = animatedSpriteRenderer.sprite;
        damageFlashStartTime = Time.time;
        damageFlashActive = true;
        animator.speed = 0f;
        animatedSpriteRenderer.color = damageFlashColor;
    }

    private void UpdateDamageFlash()
    {
        if (!damageFlashActive)
            return;

        float elapsed = Time.time - damageFlashStartTime;
        if (elapsed >= damageFlashDuration || animator == null || animatedSpriteRenderer == null)
        {
            StopDamageFlash();
            return;
        }

        // Maintient exactement la frame capturee au debut de l'effet.
        animatedSpriteRenderer.sprite = frozenDamageSprite;
        int phase = Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, damageFlashInterval));
        animatedSpriteRenderer.color = phase % 2 == 0 ? damageFlashColor : previousSpriteColor;
    }

    private void StopDamageFlash()
    {
        if (!damageFlashActive)
            return;

        damageFlashActive = false;
        if (animator != null)
            animator.speed = previousAnimatorSpeed;
        if (animatedSpriteRenderer != null)
            animatedSpriteRenderer.color = previousSpriteColor;
        frozenDamageSprite = null;
    }

    private void OnDisable()
    {
        StopDamageFlash();
        wasKnockedBack = false;
        if (animator != null)
            animator.SetBool(IsWalking, false);
    }
}
