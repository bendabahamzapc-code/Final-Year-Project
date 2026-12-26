
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Player), typeof(Rigidbody2D))]
public class PlayerWalkAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private LineRenderer grappleLine;
    [SerializeField] private SpriteRenderer animatedSpriteRenderer;

    [SerializeField] private PlayerLadderController ladderController;

    [Header("Climb Animation")]
    [SerializeField, Min(0f)] private float climbAnimationSpeed = 1f;
    [SerializeField, Min(0f)] private float minimumClimbSpeed = 0.05f;

    [Header("Facing Direction")]
    [Tooltip("Coche si les sprites originaux regardent vers la droite.")]
    [SerializeField] private bool spriteFacesRight = true;

    [Tooltip("Correction horizontale locale du sprite quand le joueur regarde a gauche.")]
    [SerializeField] private float leftFacingOffsetX = 0f;
    private float originalVisualX;
    private bool visualOffsetAvailable;

    [Header("Walk Detection")]
    [SerializeField, Min(0f)] private float minimumWalkSpeed = 0.1f;

    [Header("Damage Animation Freeze")]
    [Tooltip("Duree totale du gel de l'animation, en secondes.")]
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.6f;

    private bool wasKnockedBack;
    private bool damageFlashActive;
    private float damageFlashStartTime;
    private float previousAnimatorSpeed;
    private Sprite frozenDamageSprite;

    private int facingDirection = 1;
    private Player player;
    private Rigidbody2D rb;
    private PlayerHealth playerHealth;
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int IsJumping = Animator.StringToHash("IsJumping");
    private static readonly int IsClimbing = Animator.StringToHash("IsClimbing");
    private static readonly int ClimbSpeed = Animator.StringToHash("ClimbSpeed");
    private static readonly int GrappleState = Animator.StringToHash("GrappleState");
    private bool wasClimbing;
    private bool jumping;
    private bool jumpLeftGround;
    private float previousVerticalSpeed;

    private PlayerAttack playerAttack;
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int IsAttackAnimationPlaying = Animator.StringToHash("IsAttackAnimationPlaying");
    private bool attackAnimationRequested;
    private bool attackStateEntered;

    private void Awake()
    {
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();
        playerAttack = GetComponent<PlayerAttack>();
        if (ladderController == null)
            ladderController = GetComponent<PlayerLadderController>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animatedSpriteRenderer == null && animator != null)
            animatedSpriteRenderer = animator.GetComponentInChildren<SpriteRenderer>(true);

        // Ne jamais deplacer la racine physique du joueur.
        if (animatedSpriteRenderer != null &&
            animatedSpriteRenderer.transform != transform &&
            animatedSpriteRenderer.transform.IsChildOf(transform) &&
            animatedSpriteRenderer.GetComponentInChildren<Collider2D>(true) == null &&
            animatedSpriteRenderer.GetComponentInChildren<Rigidbody2D>(true) == null)
        {
            originalVisualX = animatedSpriteRenderer.transform.localPosition.x;
            visualOffsetAvailable = true;
        }
    }

    private void OnEnable()
    {
        if (playerAttack != null)
        {
            playerAttack.OnAttackStarted += PlayAttackAnimation;
        }
    }

    private void PlayAttackAnimation()
    {
        // Bloque les nouvelles animations pendant la pause.
        if (Time.timeScale <= 0f)
            return;

        if (animator == null)
            return;

        attackAnimationRequested = true;
        attackStateEntered = false;

        animator.SetBool(IsAttackAnimationPlaying, true);
        animator.ResetTrigger(Attack);

        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
        {
            animator.Play("Attack", 0, 0f);
        }
        else
        {
            animator.SetTrigger(Attack);
        }
    }

    private void UpdateAttackAnimation()
    {
        if (!attackAnimationRequested || animator == null)
            return;

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (state.IsName("Attack"))
        {
            attackStateEntered = true;

            if (state.normalizedTime < 1f)
                return;
        }
        else if (!attackStateEntered)
        {
            return;
        }

        attackAnimationRequested = false;
        attackStateEntered = false;

        animator.SetBool(IsAttackAnimationPlaying, false);
    }

    private void Update()
    {
        // Conserve tous les etats d'animation pendant la pause.
        if (Time.timeScale <= 0f)
            return;

        if (animator == null || player == null || rb == null)
            return;

        UpdateAttackAnimation();

        bool grounded = player.IsGrounded();
        bool moving = Mathf.Abs(rb.linearVelocity.x) > minimumWalkSpeed;
        bool grappling = grappleLine != null && grappleLine.enabled;
        bool knockedBack = playerHealth != null && playerHealth.IsKnockedBack;

        // Pour ce test, le debut du knockback signale un impact.
        if (knockedBack && !wasKnockedBack)
            PlayDamageFlash();
        wasKnockedBack = knockedBack;

        bool climbing = ladderController != null && ladderController.isActiveAndEnabled && ladderController.IsClimbing;
        bool ladderJump = wasClimbing && !climbing && !knockedBack
            && GameInput.Instance != null && GameInput.Instance.JumpPressedThisFrame
            && rb.linearVelocity.y > 0f;
        animator.SetBool(IsClimbing, climbing);
        animator.SetFloat(ClimbSpeed, climbing && Mathf.Abs(rb.linearVelocity.y) > minimumClimbSpeed
            ? climbAnimationSpeed : 0f);

        if (climbing)
        {
            jumping = false;
            jumpLeftGround = false;
            previousVerticalSpeed = rb.linearVelocity.y;
            animator.SetBool(IsJumping, false);
        }
        else if (ladderJump)
        {
            jumping = true;
            jumpLeftGround = false;
            previousVerticalSpeed = rb.linearVelocity.y;
            animator.SetBool(IsJumping, true);
        }
        else
            UpdateJumpAnimation(grounded, grappling, knockedBack);

        wasClimbing = climbing;
        animator.SetBool(IsWalking, grounded && moving && !grappling && !knockedBack && !jumping && !climbing && player.isActiveAndEnabled);
        UpdateGrappleAnimation(grounded, moving, climbing, knockedBack);
    }

    // 0 = normal, 1 = charge idle, 2 = charge walk.
    // 3 = charge jump, 4 = shoot, 5 = pull, 6 = hooked.
    private void UpdateGrappleAnimation(bool grounded, bool moving, bool climbing, bool knockedBack)
    {
        int state = 0;
        if (player.isActiveAndEnabled &&
            !climbing && !knockedBack && !attackAnimationRequested &&
            !damageFlashActive && (playerHealth == null || !playerHealth.IsDead))
        {
            if (player.IsGrappleHooked)
                state = 6;
            else if (player.IsGrapplePulling)
                state = 5;
            else if (player.IsGrappleFlying)
                state = 4;
            else if (player.IsChargingGrapple)
                state = !grounded || jumping ? 3 : (moving ? 2 : 1);
        }

        animator.SetInteger(GrappleState, state);
    }

    private void UpdateJumpAnimation(bool grounded, bool grappling, bool knockedBack)
    {
        float verticalSpeed = rb.linearVelocity.y;
        bool jumpPressed = GameInput.Instance != null && GameInput.Instance.JumpPressedThisFrame;
        // Le grappin accroche masque sa ligne mais conserve une gravite nulle.
        bool grappleActive = grappling || rb.gravityScale <= 0f;
        bool launched = player.isActiveAndEnabled && jumpPressed && verticalSpeed > 0f
            && (grounded || verticalSpeed > previousVerticalSpeed + 0.01f);

        if (!player.isActiveAndEnabled || knockedBack || grappleActive)
        {
            jumping = false;
            jumpLeftGround = false;
        }
        else if (launched)
        {
            jumping = true;
            jumpLeftGround = !grounded;
        }
        else if (jumping)
        {
            if (!grounded)
                jumpLeftGround = true;
            if (grounded && (jumpLeftGround || verticalSpeed <= 0f))
            {
                jumping = false;
                jumpLeftGround = false;
            }
        }

        previousVerticalSpeed = verticalSpeed;
        animator.SetBool(IsJumping, jumping);
    }

    private void LateUpdate()
    {
        // Fige l'orientation et la position visuelle pendant la pause.
        if (Time.timeScale <= 0f)
            return;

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

        ApplyFacingOffset();
    }

    private void ApplyFacingOffset()
    {
        if (!visualOffsetAvailable || animatedSpriteRenderer == null)
            return;

        Vector3 position = animatedSpriteRenderer.transform.localPosition;
        position.x = originalVisualX + (facingDirection < 0 ? leftFacingOffsetX : 0f);
        animatedSpriteRenderer.transform.localPosition = position;
    }

    // Point d'entree reutilisable pour une future animation Hurt
    // ou un evenement de degats. Aucun appel externe requis pour le test.
    public void PlayDamageFlash()
    {
        // Ne declenche pas de nouvel effet visuel pendant la pause.
        if (Time.timeScale <= 0f)
            return;

        if (!isActiveAndEnabled || animator == null || animatedSpriteRenderer == null || damageFlashDuration <= 0f)
            return;

        if (!damageFlashActive)
        {
            previousAnimatorSpeed = animator.speed;
        }

        frozenDamageSprite = animatedSpriteRenderer.sprite;
        damageFlashStartTime = Time.time;
        damageFlashActive = true;
        animator.speed = 0f;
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
    }

    private void StopDamageFlash()
    {
        if (!damageFlashActive)
            return;

        damageFlashActive = false;
        if (animator != null)
            animator.speed = previousAnimatorSpeed;
        frozenDamageSprite = null;
    }

    private void OnDisable()
    {
        if (visualOffsetAvailable && animatedSpriteRenderer != null)
        {
            Vector3 position = animatedSpriteRenderer.transform.localPosition;
            position.x = originalVisualX;
            animatedSpriteRenderer.transform.localPosition = position;
        }

        if (playerAttack != null)
        {
            playerAttack.OnAttackStarted -= PlayAttackAnimation;
        }

        attackAnimationRequested = false;
        attackStateEntered = false;

        if (animator != null)
        {
            animator.ResetTrigger(Attack);
            animator.SetBool(IsAttackAnimationPlaying, false);
        }

        StopDamageFlash();
        wasKnockedBack = false;
        wasClimbing = false;
        jumping = false;
        jumpLeftGround = false;
        previousVerticalSpeed = 0f;
        if (animator != null)
        {
            animator.SetBool(IsWalking, false);
            animator.SetBool(IsJumping, false);
            animator.SetBool(IsClimbing, false);
            animator.SetFloat(ClimbSpeed, 0f);
            animator.SetInteger(GrappleState, 0);
        }
    }
}
