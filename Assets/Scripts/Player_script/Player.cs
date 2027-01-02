using UnityEngine;

public class Player : MonoBehaviour
{
    // =====================================================
    // MOVEMENT
    // =====================================================

    [Header("Movement")]
    [SerializeField] private float groundMoveSpeed = 5f;
    [SerializeField] private float airMoveSpeed = 3f;

    [Tooltip("Minimum horizontal input required to move at full directional speed.")]
    [SerializeField, Range(0.01f, 1f)]
    private float horizontalInputDeadzone = 0.3f;

    [SerializeField]
    [Range(0f, 1f)]
    private float airControl = 0.7f;


    // =====================================================
    // GROUND ACCELERATION
    // =====================================================

    [Header("Ground Acceleration")]

    [Tooltip(
        "Vitesse initiale lorsque le joueur commence à se déplacer au sol."
    )]
    [SerializeField] private float groundStartingSpeed = 1.5f;

    [Tooltip(
        "Temps nécessaire pour atteindre Ground Move Speed depuis Ground Starting Speed."
    )]
    [SerializeField] private float groundAccelerationTime = 0.25f;

    [Tooltip(
        "Temps nécessaire pour ralentir de Ground Move Speed jusqu'à l'arrêt."
    )]
    [SerializeField] private float groundDecelerationTime = 0.15f;


    // =====================================================
    // JUMP
    // =====================================================

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 3f;
    [SerializeField] private float timeToJumpApex = 0.4f;
    [SerializeField] private float fallMultiplier = 2f;


    [Header("Variable Jump")]
    [SerializeField]
    [Range(0.1f, 1f)]
    private float shortJumpMultiplier = 0.5f;


    [Header("Jump Forgiveness")]
    [SerializeField] private float coyoteTime = 0.12f;

    [SerializeField]
    private float groundCheckDisableAfterJump = 0.1f;


    // =====================================================
    // GROUND CHECK
    // =====================================================

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;


    // =====================================================
    // GRAPPLE
    // =====================================================

    [Header("Grapple Settings")]
    [SerializeField] private Transform grappleOrigin;

    [SerializeField]
    [Range(0f, 1f)]
    private float chargingMoveMultiplier = 0.25f;

    [SerializeField] private float grappleLineSpeed = 25f;
    [SerializeField] private float grapplePullSpeed = 12f;
    [SerializeField] private float grappleMaxDistance = 12f;
    [SerializeField] private float grappleArrivalDistance = 0.15f;

    [SerializeField] private LayerMask grappleCollisionLayer;

    [SerializeField]
    private string grippableTag = "aggripable";


    // =====================================================
    // GRAPPLE VISUAL
    // =====================================================

    [Header("Grapple Visual")]
    [SerializeField] private LineRenderer grappleLine;


    [Header("Grapple Preview")]
    [SerializeField] private LineRenderer grapplePreviewLine;

    [SerializeField]
    private Color grapplePreviewColor =
        new Color(0.5f, 0.5f, 0.5f, 0.35f);

    [SerializeField] private float grapplePreviewWidth = 0.04f;
    [SerializeField] private float grapplePreviewLength = 12f;


    // =====================================================
    // REFERENCES
    // =====================================================

    private Rigidbody2D rb;

    private PlayerHealth playerHealth;
    private PlayerSFXController playerSFX;
    private LandingDustEffect landingDustEffect;


    // =====================================================
    // MOVEMENT VARIABLES
    // =====================================================

    private bool isGrounded;

    private float moveInput;

    private float jumpVelocity;
    private float gravityScale;

    private float coyoteTimeCounter;
    private float groundCheckDisableCounter;

    private int facingDirection = 1;

    private bool horizontalMovementLocked;

    private float attackRecoilRemaining;
    private float attackRecoilVelocity;
    private bool attackRecoilNeedsStop;

    public void StartAttackRecoil(int direction, float speed, float duration)
    {
        if (!isActiveAndEnabled || rb == null || hazardRespawnLocked ||
            isHooked || isBeingPulled || isGrapleFlying ||
            (playerHealth != null && (playerHealth.IsKnockedBack || playerHealth.IsDead)))
            return;

        if (speed <= 0f || duration <= 0f || direction == 0) return;
        attackRecoilVelocity = Mathf.Sign(direction) * speed;
        attackRecoilRemaining = duration;
        attackRecoilNeedsStop = false;
    }

    private void ClearAttackRecoil()
    {
        attackRecoilRemaining = 0f;
        attackRecoilNeedsStop = false;
    }



    // =====================================================
    // LANDING
    // =====================================================

    private bool waitingForLandingSFX;


    // =====================================================
    // GRAPPLE STATE
    // =====================================================

    private bool isChargingGrapple;
    private bool isGrapleFlying;
    private bool isBeingPulled;
    private bool isHooked;

    // Read-only grapple state for visual animation scripts.
    public bool IsChargingGrapple => isChargingGrapple;
    public bool IsGrappleFlying => isGrapleFlying;
    public bool IsGrapplePulling => isBeingPulled;
    public bool IsGrappleHooked => isHooked;
    public bool IsGrappleActionLocked => isGrapleFlying || isBeingPulled || isHooked;

    private bool normalJumpUsed;
    private bool grappleExitJumpUsed;
    private bool unusedJumpAfterMiss;

    // Un nouvel accrochage en l'air est autorise apres une traction terminee.
    private bool wallChainActive;
    private Transform lastCompletedGrappleTarget;
    private Vector2 lastCompletedGrappleDirection;

    private Vector2 grappleDirection;

    private Vector2 currentGrappleEndPoint;

    /*
     * Position fixe utilisée comme sécurité / fallback.
     */
    private Vector2 grappleTargetPoint;


    // =====================================================
    // MOVING GRAPPLE TARGET
    // =====================================================

    /*
     * Objet réellement attrapé par le grappin.
     *
     * Si cet objet bouge, le point d'accroche
     * bougera avec lui.
     */
    private Transform grappleTargetTransform;

    /*
     * Position du point d'impact relativement
     * à l'objet attrapé.
     */
    private Vector3 grappleTargetLocalPoint;

    /*
     * Position du Player relativement à l'objet
     * une fois complètement accroché.
     */
    private Vector3 hookedLocalPosition;


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        playerHealth =
            GetComponent<PlayerHealth>();

        playerSFX =
            GetComponent<PlayerSFXController>();

        landingDustEffect =
            GetComponent<LandingDustEffect>();

        if (grappleLine == null)
        {
            grappleLine =
                GetComponent<LineRenderer>();
        }
    }


    private void OnDisable()
    {
        ClearAttackRecoil();
    }

    private void Start()
    {
        CalculateJumpValues();

        if (grappleLine != null)
        {
            grappleLine.positionCount = 2;
            grappleLine.enabled = false;
        }

        if (grapplePreviewLine != null)
        {
            grapplePreviewLine.positionCount = 2;
            grapplePreviewLine.enabled = false;

            grapplePreviewLine.startColor =
                grapplePreviewColor;

            grapplePreviewLine.endColor =
                grapplePreviewColor;

            grapplePreviewLine.startWidth =
                grapplePreviewWidth;

            grapplePreviewLine.endWidth =
                grapplePreviewWidth;
        }
    }


    private void Update()
    {
        if (hazardRespawnLocked) return;
        moveInput =
            IsGrappleActionLocked ? 0f : ReadHorizontalInput();

        if (moveInput > 0f)
        {
            facingDirection = 1;
        }
        else if (moveInput < 0f)
        {
            facingDirection = -1;
        }

        CheckGround();

        CheckForFalling();

        UpdateCoyoteTime();

        HandleJumpInput();

        HandleGrappleInput();

        UpdateGrappleLineVisual();

        UpdateGrapplePreviewLine();
    }


    private void FixedUpdate()
    {
        if (hazardRespawnLocked || isHooked || isBeingPulled || isGrapleFlying ||
            (playerHealth != null && (playerHealth.IsKnockedBack || playerHealth.IsDead)))
            ClearAttackRecoil();
        if (hazardRespawnLocked) return;
        if (
            playerHealth != null &&
            playerHealth.IsKnockedBack
        )
        {
            return;
        }

        // =================================================
        // ACCROCHÉ
        // =================================================

        if (isHooked)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            /*
             * NOUVEAU :
             *
             * si l'objet attrapé bouge,
             * le joueur bouge avec lui.
             */
            FollowMovingGrappleTarget();

            return;
        }

        // =================================================
        // GRAPPIN EN VOL
        // =================================================

        if (isGrapleFlying)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            MoveGrappleLine();

            return;
        }

        // =================================================
        // JOUEUR TIRÉ
        // =================================================

        if (isBeingPulled)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            PullPlayerToGrapplePoint();

            return;
        }

        if (attackRecoilRemaining > 0f)
        {
            float step = Mathf.Min(attackRecoilRemaining, Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(attackRecoilVelocity * step / Time.fixedDeltaTime, rb.linearVelocity.y);
            attackRecoilRemaining = Mathf.Max(0f, attackRecoilRemaining - step);
            attackRecoilNeedsStop = true;
            ApplyBetterFall();
            return;
        }
        if (attackRecoilNeedsStop)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            attackRecoilNeedsStop = false;
        }

        Move();

        ApplyBetterFall();
    }


    // =====================================================
    // JUMP
    // =====================================================

    private void HandleJumpInput()
    {
        // Le saut reste bloque tant que le grappin n'a pas touche une surface agrippable.
        if (isGrapleFlying ||
            ((isHooked || isBeingPulled) && playerHealth != null &&
                (playerHealth.IsKnockedBack || playerHealth.IsDead)))
        {
            return;
        }

        if (JumpPressedThisFrame())
        {
            if (isHooked || isBeingPulled)
            {
                if (!grappleExitJumpUsed)
                    ForceExitGrappleAndJump();
                return;
            }

            if (!normalJumpUsed && !grappleExitJumpUsed &&
                (coyoteTimeCounter > 0f || unusedJumpAfterMiss))
            {
                Jump();
            }
        }

        if (
            JumpReleasedThisFrame() &&
            rb.linearVelocity.y > 0f &&
            !isHooked &&
            !isBeingPulled &&
            !isGrapleFlying
        )
        {
            CutJump();
        }
    }


    private void Jump()
    {
        normalJumpUsed = true;
        unusedJumpAfterMiss = false;
        coyoteTimeCounter = 0f;

        groundCheckDisableCounter =
            groundCheckDisableAfterJump;

        rb.gravityScale =
            gravityScale;

        rb.linearVelocity =
            new Vector2(
                rb.linearVelocity.x,
                jumpVelocity
            );

        waitingForLandingSFX = true;

        if (playerSFX != null)
        {
            playerSFX.PlayJump();
        }
    }


    private void CutJump()
    {
        rb.linearVelocity =
            new Vector2(
                rb.linearVelocity.x,
                rb.linearVelocity.y *
                shortJumpMultiplier
            );
    }


    // =====================================================
    // LANDING / FALL
    // =====================================================

    private void CheckForFalling()
    {
        if (
            !isGrounded &&
            rb.linearVelocity.y < -0.1f &&
            !isHooked &&
            !isBeingPulled &&
            !isGrapleFlying
        )
        {
            waitingForLandingSFX = true;
        }
    }


    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        TryRestoreJumpAndGrapple(collision);

        if (!waitingForLandingSFX)
        {
            return;
        }

        int collisionLayer =
            1 << collision.gameObject.layer;

        if (
            (groundLayer.value & collisionLayer)
            == 0
        )
        {
            return;
        }

        foreach (
            ContactPoint2D contact
            in collision.contacts
        )
        {
            /*
             * Le joueur doit toucher le sol
             * par dessous ses pieds.
             */
            if (contact.normal.y > 0.5f)
            {
                if (playerSFX != null)
                {
                    playerSFX.PlayLanding();
                }

                if (landingDustEffect != null)
                {
                    landingDustEffect.Play();
                }

                waitingForLandingSFX = false;

                return;
            }
        }
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        TryRestoreJumpAndGrapple(collision);
    }

    private void TryRestoreJumpAndGrapple(Collision2D collision)
    {
        if ((!normalJumpUsed && !grappleExitJumpUsed && !unusedJumpAfterMiss) ||
            hazardRespawnLocked || IsGrappleActionLocked ||
            groundCheckDisableCounter > 0f || rb.linearVelocity.y > 0.1f)
            return;

        if ((groundLayer.value & (1 << collision.gameObject.layer)) == 0)
            return;

        // Seul un vrai contact avec le sol recharge les capacites.
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                normalJumpUsed = false;
                grappleExitJumpUsed = false;
                unusedJumpAfterMiss = false;
                ResetWallChain();
                return;
            }
        }
    }


    // =====================================================
    // HORIZONTAL MOVEMENT LOCK
    // =====================================================

    public void LockHorizontalMovement(bool locked)
    {
        horizontalMovementLocked = locked;

        if (locked)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );
        }
    }


    // =====================================================
    // GRAPPLE INPUT
    // =====================================================

    private void HandleGrappleInput()
    {
        /*
         * Empêche de charger ou tirer le grappin
         * pendant Pause / Game Over.
         */
        if (Time.timeScale == 0f)
        {
            if (isChargingGrapple)
            {
                isChargingGrapple = false;

                if (playerSFX != null)
                {
                    playerSFX.StopGrappleCharge();
                }

                if (grapplePreviewLine != null)
                {
                    grapplePreviewLine.enabled = false;
                }
            }

            return;
        }

        if (grappleExitJumpUsed || IsGrappleActionLocked)
        {
            return;
        }

        if (GrapplePressedThisFrame())
        {
            if (
                isHooked ||
                isBeingPulled ||
                isGrapleFlying
            )
            {
                return;
            }

            isChargingGrapple = true;

            if (playerSFX != null)
            {
                playerSFX.StartGrappleCharge();
            }
        }

        if (GrappleReleasedThisFrame())
        {
            if (!isChargingGrapple)
            {
                return;
            }

            isChargingGrapple = false;

            if (playerSFX != null)
            {
                playerSFX.StopGrappleCharge();
            }

            FireGrapple();
        }
    }


    // =====================================================
    // FIRE GRAPPLE
    // =====================================================

    private void FireGrapple()
    {
        if (grappleExitJumpUsed || IsGrappleActionLocked)
        {
            return;
        }

        if (Time.timeScale == 0f)
        {
            return;
        }

        /*
         * On oublie l'ancien objet attrapé.
         */
        grappleTargetTransform = null;

        if (grapplePreviewLine != null)
        {
            grapplePreviewLine.enabled = false;
        }

        /*
         * Le grappin part actuellement uniquement
         * à gauche ou à droite.
         */
        grappleDirection =
            new Vector2(
                facingDirection,
                0f
            );

        currentGrappleEndPoint =
            grappleOrigin.position;

        isGrapleFlying = true;
        isBeingPulled = false;
        isHooked = false;

        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        if (playerSFX != null)
        {
            playerSFX.StartGrappleShot();
        }

        if (grappleLine != null)
        {
            grappleLine.enabled = true;

            grappleLine.SetPosition(
                0,
                grappleOrigin.position
            );

            grappleLine.SetPosition(
                1,
                currentGrappleEndPoint
            );
        }
    }


    // =====================================================
    // GRAPPLE FLYING
    // =====================================================

    private void MoveGrappleLine()
    {
        Vector2 previousPoint =
            currentGrappleEndPoint;

        Vector2 nextPoint =
            currentGrappleEndPoint +
            grappleDirection *
            grappleLineSpeed *
            Time.fixedDeltaTime;

        float distanceThisFrame =
            Vector2.Distance(
                previousPoint,
                nextPoint
            );

        RaycastHit2D hit =
            Physics2D.Raycast(
                previousPoint,
                grappleDirection,
                distanceThisFrame,
                grappleCollisionLayer
            );

        // En repartant du mur, le rayon peut commencer dans son collider.
        // Ignore seulement cet impact a distance zero, en direction opposee.
        if (wallChainActive && IsLastGrappleTarget(hit) &&
            hit.fraction <= 0f &&
            Vector2.Dot(grappleDirection, lastCompletedGrappleDirection) < 0f)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(
                previousPoint, grappleDirection, distanceThisFrame,
                grappleCollisionLayer);

            hit = default(RaycastHit2D);
            foreach (RaycastHit2D candidate in hits)
            {
                if (IsLastGrappleTarget(candidate) && candidate.fraction <= 0f)
                    continue;

                hit = candidate;
                break;
            }
        }

        if (hit.collider != null)
        {
            currentGrappleEndPoint =
                hit.point;

            // =============================================
            // OBJET AGRIPPABLE
            // =============================================

if (
    hit.collider.CompareTag(
        grippableTag
    )
)
            {
                /*
                 * Position d'origine dans le monde.
                 */
                grappleTargetPoint =
                    hit.point;

                /*
                 * NOUVEAU :
                 *
                 * On mémorise quel objet a été touché.
                 */
                grappleTargetTransform =
                    hit.collider.transform;

                /*
                 * On transforme le point d'impact
                 * en coordonnées locales de l'objet.
                 *
                 * Ainsi, si l'objet bouge,
                 * ce point bouge avec lui.
                 */
                grappleTargetLocalPoint =
                    grappleTargetTransform
                    .InverseTransformPoint(
                        hit.point
                    );

                if (playerSFX != null)
                {
                    playerSFX.StopGrappleShot();
                    playerSFX.PlayGrappleValidHit();
                }

                StartPullingPlayer();
            }

            // =============================================
            // OBJET NON AGRIPPABLE
            // =============================================

            else
            {
                if (playerSFX != null)
                {
                    playerSFX.StopGrappleShot();
                    playerSFX.PlayGrappleInvalidHit();
                }

                FinishMissedGrapple();
            }

            return;
        }

        currentGrappleEndPoint =
            nextPoint;

        float distanceFromOrigin =
            Vector2.Distance(
                grappleOrigin.position,
                currentGrappleEndPoint
            );

        if (
            distanceFromOrigin >=
            grappleMaxDistance
        )
        {
            FinishMissedGrapple();
        }
    }


    private bool IsLastGrappleTarget(RaycastHit2D hit)
    {
        return hit.collider != null && lastCompletedGrappleTarget != null &&
            hit.collider.transform == lastCompletedGrappleTarget;
    }

    private bool IsRepeatedWallFace(RaycastHit2D hit)
    {
        // Deux faces opposees peuvent appartenir a la meme Tilemap.
        return wallChainActive && IsLastGrappleTarget(hit) &&
            Vector2.Dot(grappleDirection, lastCompletedGrappleDirection) > 0f;
    }

    private void ResetWallChain()
    {
        wallChainActive = false;
        lastCompletedGrappleTarget = null;
        lastCompletedGrappleDirection = Vector2.zero;
    }


    // =====================================================
    // CURRENT GRAPPLE TARGET
    // =====================================================

    private Vector2 GetCurrentGrappleTargetPosition()
    {
        /*
         * Si l'objet existe encore,
         * on récupère le point local converti
         * vers sa nouvelle position dans le monde.
         */
        if (grappleTargetTransform != null)
        {
            return
                grappleTargetTransform.TransformPoint(
                    grappleTargetLocalPoint
                );
        }

        /*
         * Sécurité pour un point statique.
         */
        return grappleTargetPoint;
    }


    // =====================================================
    // START PULL
    // =====================================================

    private void StartPullingPlayer()
    {
        isGrapleFlying = false;
        isBeingPulled = true;
        isHooked = false;

        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        if (playerSFX != null)
        {
            playerSFX.StartGrappleMovement();
        }
    }


    // =====================================================
    // PULL PLAYER
    // =====================================================

    private void PullPlayerToGrapplePoint()
    {
        Vector2 targetPosition =
            GetCurrentGrappleTargetPosition();

        Vector2 currentPosition =
            rb.position;

        Vector2 newPosition =
            Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                grapplePullSpeed *
                Time.fixedDeltaTime
            );

        rb.MovePosition(newPosition);

        float distanceToTarget =
            Vector2.Distance(
                newPosition,
                targetPosition
            );

        if (
            distanceToTarget <=
            grappleArrivalDistance
        )
        {
            /*
             * On récupère encore une fois
             * la position car la plateforme
             * a pu bouger pendant le trajet.
             */
            targetPosition =
                GetCurrentGrappleTargetPosition();

            rb.position =
                targetPosition;

            rb.linearVelocity =
                Vector2.zero;

            rb.gravityScale = 0f;

            isBeingPulled = false;
            isGrapleFlying = false;
            isHooked = true;

            if (playerSFX != null)
            {
                playerSFX.StopGrappleMovement();
            }

            /*
             * NOUVEAU :
             *
             * Une fois accroché,
             * on mémorise la position du joueur
             * relativement à l'objet.
             */
            if (grappleTargetTransform != null)
            {
                hookedLocalPosition =
                    grappleTargetTransform
                    .InverseTransformPoint(
                        rb.position
                    );
            }

            if (grappleLine != null)
            {
                grappleLine.enabled = false;
            }
        }
    }


    // =====================================================
    // FOLLOW MOVING GRAPPLE TARGET
    // =====================================================

    private void FollowMovingGrappleTarget()
    {
        if (!isHooked)
        {
            return;
        }

        /*
         * Objet détruit ou inexistant :
         * on reste simplement accroché
         * au dernier point connu.
         */
        if (grappleTargetTransform == null)
        {
            return;
        }

        /*
         * Convertit la position locale mémorisée
         * vers la position actuelle dans le monde.
         *
         * Donc si la plateforme se déplace,
         * le joueur se déplace avec elle.
         */
        Vector2 newPlayerPosition =
            grappleTargetTransform.TransformPoint(
                hookedLocalPosition
            );

        rb.MovePosition(
            newPlayerPosition
        );

        rb.linearVelocity =
            Vector2.zero;
    }


    // =====================================================
    // EXIT GRAPPLE + JUMP
    // =====================================================

    private void ForceExitGrappleAndJump()
    {
        if ((!isHooked && !isBeingPulled) || grappleExitJumpUsed)
            return;

        // Seul un accrochage complet (et non le simple impact du grappin)
        // donne le droit de lancer un nouveau grappin en l'air.
        bool completedAttachment = isHooked && grappleTargetTransform != null;

        normalJumpUsed = true;
        grappleExitJumpUsed = !completedAttachment;
        unusedJumpAfterMiss = false;

        if (completedAttachment)
        {
            wallChainActive = true;
            lastCompletedGrappleTarget = grappleTargetTransform;
            lastCompletedGrappleDirection = grappleDirection;
        }

        isHooked = false;
        isBeingPulled = false;
        isGrapleFlying = false;
        isChargingGrapple = false;

        /*
         * Le joueur n'est plus attaché
         * à l'objet mobile.
         */
        grappleTargetTransform = null;

        coyoteTimeCounter = 0f;

        groundCheckDisableCounter =
            groundCheckDisableAfterJump;

        rb.gravityScale =
            gravityScale;

        rb.linearVelocity =
            Vector2.zero;

        if (grappleLine != null)
        {
            grappleLine.enabled = false;
        }

        if (grapplePreviewLine != null)
        {
            grapplePreviewLine.enabled = false;
        }

        if (playerSFX != null)
        {
            playerSFX.StopAllGrappleSounds();
            playerSFX.PlayJump();
        }

        waitingForLandingSFX = true;

        rb.linearVelocity =
            new Vector2(
                rb.linearVelocity.x,
                jumpVelocity
            );
    }


    // =====================================================
    // CANCEL GRAPPLE
    // =====================================================

    private void FinishMissedGrapple()
    {
        // Apres un accrochage complet, un tir rate termine l'enchainement.
        // Avant le premier accrochage, les regles du tir rate restent identiques.
        if (wallChainActive)
            grappleExitJumpUsed = true;

        // Un tir rate ne consomme pas le saut normal et ne le recharge pas.
        unusedJumpAfterMiss = !normalJumpUsed && !grappleExitJumpUsed;
        CancelGrapple();
    }

    private void CancelGrapple()
    {
        isGrapleFlying = false;
        isBeingPulled = false;
        isHooked = false;
        isChargingGrapple = false;

        /*
         * On enlève toute référence
         * vers l'ancien objet attrapé.
         */
        grappleTargetTransform = null;

        rb.gravityScale =
            gravityScale;

        if (grappleLine != null)
        {
            grappleLine.enabled = false;
        }

        if (grapplePreviewLine != null)
        {
            grapplePreviewLine.enabled = false;
        }

        if (playerSFX != null)
        {
            playerSFX.StopAllGrappleSounds();
        }
    }


    // =====================================================
    // GRAPPLE LINE VISUAL
    // =====================================================

    private void UpdateGrappleLineVisual()
    {
        if (
            grappleLine == null ||
            !grappleLine.enabled ||
            grappleOrigin == null
        )
        {
            return;
        }

        Vector3 startPoint =
            grappleOrigin.position;

        Vector3 endPoint;

        if (
            isBeingPulled ||
            isHooked
        )
        {
            /*
             * NOUVEAU :
             * la ligne suit elle aussi
             * l'objet mobile.
             */
            endPoint =
                GetCurrentGrappleTargetPosition();
        }
        else
        {
            endPoint =
                currentGrappleEndPoint;
        }

        grappleLine.SetPosition(
            0,
            startPoint
        );

        grappleLine.SetPosition(
            1,
            endPoint
        );
    }


    // =====================================================
    // GRAPPLE PREVIEW
    // =====================================================

    private void UpdateGrapplePreviewLine()
    {
        if (
            grapplePreviewLine == null ||
            grappleOrigin == null
        )
        {
            return;
        }

        if (
            !isChargingGrapple ||
            isGrapleFlying ||
            isBeingPulled ||
            isHooked
        )
        {
            grapplePreviewLine.enabled = false;
            return;
        }

        grapplePreviewLine.enabled = true;

        grapplePreviewLine.startColor =
            grapplePreviewColor;

        grapplePreviewLine.endColor =
            grapplePreviewColor;

        grapplePreviewLine.startWidth =
            grapplePreviewWidth;

        grapplePreviewLine.endWidth =
            grapplePreviewWidth;

        Vector3 startPoint =
            grappleOrigin.position;

        Vector3 direction =
            new Vector3(
                facingDirection,
                0f,
                0f
            );

        Vector3 endPoint =
            startPoint +
            direction *
            grapplePreviewLength;

        grapplePreviewLine.SetPosition(
            0,
            startPoint
        );

        grapplePreviewLine.SetPosition(
            1,
            endPoint
        );
    }


    // =====================================================
    // NORMAL MOVEMENT
    // =====================================================

    private void Move()
    {
        if (horizontalMovementLocked)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );

            return;
        }

        /*
         * L'accélération / décélération progressive
         * concerne uniquement le déplacement au sol.
         *
         * Le déplacement aérien reste exactement
         * comme avant.
         */
        if (isGrounded)
        {
            HandleGroundMovement();
            return;
        }

        float targetSpeed =
            moveInput *
            airMoveSpeed *
            airControl;

        if (isChargingGrapple)
        {
            targetSpeed *=
                chargingMoveMultiplier;
        }

        rb.linearVelocity =
            new Vector2(
                targetSpeed,
                rb.linearVelocity.y
            );
    }


    // =====================================================
    // GROUND ACCELERATION / DECELERATION
    // =====================================================

    private void HandleGroundMovement()
    {
        float input =
            Mathf.Clamp(
                moveInput,
                -1f,
                1f
            );

        float speedMultiplier = 1f;

        if (isChargingGrapple)
        {
            speedMultiplier =
                chargingMoveMultiplier;
        }

        float maximumSpeed =
            groundMoveSpeed *
            speedMultiplier;

        float inputMagnitude =
            Mathf.Abs(input);

        float targetSpeed =
            input *
            maximumSpeed;

        float targetMagnitude =
            Mathf.Abs(targetSpeed);

        float startingSpeed =
            Mathf.Min(
                groundStartingSpeed *
                inputMagnitude,
                targetMagnitude
            );

        float currentSpeed =
            rb.linearVelocity.x;


        // =================================================
        // AUCUN INPUT : RALENTISSEMENT JUSQU'À 0
        // =================================================

        if (inputMagnitude <= 0.01f)
        {
            currentSpeed =
                DecelerateGroundSpeed(
                    currentSpeed,
                    0f
                );

            rb.linearVelocity =
                new Vector2(
                    currentSpeed,
                    rb.linearVelocity.y
                );

            return;
        }


        float direction =
            Mathf.Sign(input);


        // =================================================
        // CHANGEMENT DE DIRECTION
        // =================================================

        bool movingOppositeDirection =
            currentSpeed *
            direction <
            -0.01f;

        if (movingOppositeDirection)
        {
            /*
             * On freine d'abord jusqu'à 0.
             * Une fois arrêté, le joueur repart
             * dans la nouvelle direction avec
             * Ground Starting Speed.
             */
            currentSpeed =
                DecelerateGroundSpeed(
                    currentSpeed,
                    0f
                );

            if (
                Mathf.Abs(currentSpeed) <=
                0.01f
            )
            {
                currentSpeed =
                    direction *
                    startingSpeed;
            }

            rb.linearVelocity =
                new Vector2(
                    currentSpeed,
                    rb.linearVelocity.y
                );

            return;
        }


        // =================================================
        // DÉMARRAGE
        // =================================================

        if (
            Mathf.Abs(currentSpeed) <=
            0.01f
        )
        {
            currentSpeed =
                direction *
                startingSpeed;
        }


        // =================================================
        // VITESSE AU-DESSUS DE LA NOUVELLE LIMITE
        // =================================================

        if (
            Mathf.Abs(currentSpeed) >
            targetMagnitude
        )
        {
            currentSpeed =
                DecelerateGroundSpeed(
                    currentSpeed,
                    targetSpeed
                );
        }

        // =================================================
        // ACCÉLÉRATION VERS LA VITESSE CIBLE
        // =================================================

        else
        {
            if (
                groundAccelerationTime <=
                0f
            )
            {
                currentSpeed =
                    targetSpeed;
            }
            else
            {
                float accelerationDistance =
                    Mathf.Max(
                        0f,
                        targetMagnitude -
                        startingSpeed
                    );

                if (
                    accelerationDistance <=
                    0.001f
                )
                {
                    currentSpeed =
                        targetSpeed;
                }
                else
                {
                    float accelerationRate =
                        accelerationDistance /
                        groundAccelerationTime;

                    currentSpeed =
                        Mathf.MoveTowards(
                            currentSpeed,
                            targetSpeed,
                            accelerationRate *
                            Time.fixedDeltaTime
                        );
                }
            }
        }


        rb.linearVelocity =
            new Vector2(
                currentSpeed,
                rb.linearVelocity.y
            );
    }


    private float DecelerateGroundSpeed(
        float currentSpeed,
        float targetSpeed
    )
    {
        if (
            groundDecelerationTime <=
            0f
        )
        {
            return targetSpeed;
        }

        float decelerationRate =
            groundMoveSpeed /
            groundDecelerationTime;

        return
            Mathf.MoveTowards(
                currentSpeed,
                targetSpeed,
                decelerationRate *
                Time.fixedDeltaTime
            );
    }


    // =====================================================
    // FALL
    // =====================================================

    private void ApplyBetterFall()
    {
        if (rb.linearVelocity.y < 0f)
        {
            rb.gravityScale =
                gravityScale *
                fallMultiplier;
        }
        else
        {
            rb.gravityScale =
                gravityScale;
        }
    }


    // =====================================================
    // GROUND
    // =====================================================

    private void CheckGround()
    {
        if (
            groundCheckDisableCounter > 0f
        )
        {
            isGrounded = false;
            return;
        }

        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded =
            Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            );
    }


    private void UpdateCoyoteTime()
    {
        if (IsGrappleActionLocked)
        {
            coyoteTimeCounter = 0f;
            return;
        }

        if (
            groundCheckDisableCounter > 0f
        )
        {
            groundCheckDisableCounter -=
                Time.deltaTime;

            coyoteTimeCounter = 0f;

            return;
        }

        if (isGrounded)
        {
            coyoteTimeCounter =
                coyoteTime;
        }
        else
        {
            coyoteTimeCounter -=
                Time.deltaTime;
        }
    }


    // =====================================================
    // JUMP VALUES
    // =====================================================

    private void CalculateJumpValues()
    {
        float gravity =
            (2f * jumpHeight) /
            Mathf.Pow(
                timeToJumpApex,
                2f
            );

        jumpVelocity =
            gravity *
            timeToJumpApex;

        gravityScale =
            gravity /
            Mathf.Abs(
                Physics2D.gravity.y
            );

        rb.gravityScale =
            gravityScale;
    }


    // =====================================================
    // INPUT SYSTEM
    // =====================================================

    private float ReadHorizontalInput()
    {
        if (GameInput.Instance == null)
        {
            return 0f;
        }

        float rawInput = GameInput.Instance.MoveHorizontal;

        return Mathf.Abs(rawInput) >= horizontalInputDeadzone
            ? Mathf.Sign(rawInput)
            : 0f;
    }


    private bool JumpPressedThisFrame()
    {
        if (GameInput.Instance == null)
        {
            return false;
        }

        return
            GameInput.Instance.JumpPressedThisFrame;
    }


    private bool JumpReleasedThisFrame()
    {
        if (GameInput.Instance == null)
        {
            return false;
        }

        return
            GameInput.Instance.JumpReleasedThisFrame;
    }


    private bool GrapplePressedThisFrame()
    {
        if (GameInput.Instance == null)
        {
            return false;
        }

        return
            GameInput.Instance.GrapplePressedThisFrame;
    }


    private bool GrappleReleasedThisFrame()
    {
        if (GameInput.Instance == null)
        {
            return false;
        }

        return
            GameInput.Instance.GrappleReleasedThisFrame;
    }


    // =====================================================
    // PUBLIC
    // =====================================================

    private bool hazardRespawnLocked;

    public void SetHazardRespawnLocked(bool locked)
    {
        hazardRespawnLocked = locked;
        if (locked)
        {
            ClearAttackRecoil();
            CancelGrapple();
            moveInput = 0f;
            coyoteTimeCounter = 0f;
            groundCheckDisableCounter = 0f;
            waitingForLandingSFX = false;
        }
        else
        {
            // Le respawn sur une position sure reinitialise les capacites.
            normalJumpUsed = false;
            grappleExitJumpUsed = false;
            unusedJumpAfterMiss = false;
            ResetWallChain();
            CheckGround();
        }
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }


    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        groundMoveSpeed =
            Mathf.Max(
                0f,
                groundMoveSpeed
            );

        airMoveSpeed =
            Mathf.Max(
                0f,
                airMoveSpeed
            );

        groundStartingSpeed =
            Mathf.Clamp(
                groundStartingSpeed,
                0f,
                groundMoveSpeed
            );

        groundAccelerationTime =
            Mathf.Max(
                0f,
                groundAccelerationTime
            );

        groundDecelerationTime =
            Mathf.Max(
                0f,
                groundDecelerationTime
            );


        if (timeToJumpApex <= 0.05f)
        {
            timeToJumpApex = 0.05f;
        }

        if (jumpHeight <= 0.1f)
        {
            jumpHeight = 0.1f;
        }

        if (fallMultiplier < 1f)
        {
            fallMultiplier = 1f;
        }

        shortJumpMultiplier =
            Mathf.Clamp(
                shortJumpMultiplier,
                0.1f,
                1f
            );

        if (coyoteTime < 0f)
        {
            coyoteTime = 0f;
        }

        if (
            groundCheckDisableAfterJump < 0f
        )
        {
            groundCheckDisableAfterJump = 0f;
        }

        chargingMoveMultiplier =
            Mathf.Clamp01(
                chargingMoveMultiplier
            );

        if (grappleLineSpeed <= 0f)
        {
            grappleLineSpeed = 1f;
        }

        if (grapplePullSpeed <= 0f)
        {
            grapplePullSpeed = 1f;
        }

        if (grappleMaxDistance <= 0f)
        {
            grappleMaxDistance = 1f;
        }

        if (
            grappleArrivalDistance <= 0.01f
        )
        {
            grappleArrivalDistance = 0.01f;
        }
    }


    // =====================================================
    // GIZMOS
    // =====================================================

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }

        if (grappleOrigin != null)
        {
            Gizmos.DrawWireSphere(
                grappleOrigin.position,
                0.1f
            );
        }
    }
}