using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class HunterJumpEnemy : MonoBehaviour
{
    // =====================================================
    // REFERENCES
    // =====================================================

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;

    [Tooltip("Point placé sous les pieds de l'ennemi.")]
    [SerializeField] private Transform groundCheck;

    [Tooltip("Objet visuel à retourner gauche/droite.")]
    [SerializeField] private Transform visualTransform;

    private EnemyDeathController deathController;


    // =====================================================
    // PLAYER DETECTION
    // =====================================================

    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Rayon du demi-cercle supérieur de détection.")]
    [SerializeField] private float detectionDistance = 6f;


    // =====================================================
    // PATROL WALL
    // =====================================================

    [Header("Patrol Wall")]
    [SerializeField] private string patrolWallTag = "mur patrouille";

    [Header("Wall Jump Attack")]
    [SerializeField] private bool enableWallJumpAttack = true;
    [SerializeField, Min(0f)] private float wallRetreatDistance = 2f;
    [SerializeField, Min(0.01f)] private float wallRetreatSpeed = 3f;
    [SerializeField, Min(0f)] private float preJumpDelay = 0.15f;


    // =====================================================
    // SEARCH
    // =====================================================

    public enum StartDirection
    {
        Left,
        Right
    }


    [Header("Search Phase")]

    [Tooltip("Vitesse de déplacement pendant la patrouille.")]
    [SerializeField] private float searchMoveSpeed = 1.5f;

    [Tooltip("Direction dans laquelle l'ennemi commence sa patrouille.")]
    [SerializeField] private StartDirection startingDirection =
        StartDirection.Right;


    // =====================================================
    // ENGAGE JUMP
    // =====================================================

    [Header("Engage Jump")]
    [SerializeField] private float engageJumpHeight = 0.8f;

    [SerializeField] private float engageJumpSpeed = 5f;


    // =====================================================
    // CHASE
    // =====================================================

    [Header("Chase Phase")]
    [SerializeField] private float chaseMoveSpeed = 3f;

    [Tooltip("Duree maximale de la poursuite en secondes avant de passer en Cooldown.")]
    [SerializeField, Min(0f)] private float maxChaseDuration = 5f;

    [SerializeField] private float attackStartDistance = 1.5f;


    // =====================================================
    // ATTACK CHARGE
    // =====================================================

    [Header("Attack Charge")]
    [SerializeField] private float attackChargeTime = 0.7f;


    // =====================================================
    // ATTACK JUMP
    // =====================================================

    [Header("Attack Jump")]
    [SerializeField] private float attackJumpHeight = 3f;

    [SerializeField] private float attackTimeToJumpApex = 0.4f;

    [SerializeField] private float attackHorizontalSpeed = 6f;

    [SerializeField] private float attackFallMultiplier = 2f;


    // =====================================================
    // ATTACK RESULT
    // =====================================================

    [Header("Attack Result")]
    [SerializeField] private float attackResultDisplayTime = 0.3f;


    // =====================================================
    // COOLDOWN
    // =====================================================

    [Header("Cooldown")]
    [SerializeField] private float cooldownTime = 1.5f;


    // =====================================================
    // GROUND
    // =====================================================

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private float groundCheckRadius = 0.15f;


    // =====================================================
    // VISUAL
    // =====================================================

    [Header("Visual")]

    [Tooltip("Active si le sprite regarde naturellement vers la droite.")]
    [SerializeField] private bool spriteFacesRight = true;


    // =====================================================
    // DEBUG
    // =====================================================

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;


    // =====================================================
    // STATES
    // =====================================================

    public enum EnemyState
    {
        Search,
        EngageJump,
        Chase,
        ChargeAttack,
        AttackJump,
        AttackHit,
        AttackMiss,
        Cooldown,
        WallRetreat,
        WallWait
    }


    [Header("Current State - Debug")]
    [SerializeField] private EnemyState currentState =
        EnemyState.Search;


    public EnemyState CurrentState
    {
        get
        {
            // Conserve l'animation de Chase pendant le recul.
            if (currentState == EnemyState.WallRetreat)
                return EnemyState.Chase;

            // Reutilise l'etat visuel d'attente existant.
            if (currentState == EnemyState.WallWait)
                return EnemyState.Cooldown;

            return currentState;
        }
    }


    // =====================================================
    // PRIVATE
    // =====================================================

    private Transform player;

    private int searchDirection = 1;

    private float currentFacingDirection = 1f;

    private bool isGrounded;


    // =====================================================
    // GRAVITY
    // =====================================================

    private float normalGravityScale;

    private float engageGravityScale;

    private float attackGravityScale;


    // =====================================================
    // ENGAGE
    // =====================================================

    private bool engageHasLeftGround;


    // =====================================================
    // CHASE TIMER
    // =====================================================

    private float chaseElapsedTime;


    // =====================================================
    // ATTACK
    // =====================================================

    private float attackJumpVelocity;

    private bool attackHasLeftGround;

    private bool attackHitPlayer;

    private float attackChargeTimer;

    private float lockedAttackDirection = 1f;

    private bool wallJumpAttack;
    private float wallAttackDirection;
    private float wallRetreatStartX;
    private float wallRetreatElapsed;
    private float wallWaitTimer;
    private float wallAttackElapsed;


    // =====================================================
    // RESULT
    // =====================================================

    private float attackResultTimer;


    // =====================================================
    // COOLDOWN
    // =====================================================

    private float cooldownTimer;


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        if (rb == null)
        {
            rb =
                GetComponent<Rigidbody2D>();
        }


        deathController =
            GetComponent<EnemyDeathController>();


        normalGravityScale =
            rb.gravityScale;


        if (visualTransform == null)
        {
            visualTransform =
                transform;
        }


        searchDirection =
            startingDirection ==
            StartDirection.Right
                ? 1
                : -1;


        CalculateJumpValues();
    }


    private void Start()
    {
        FindPlayer();

        EnterSearch();
    }


    private void Update()
    {
        if (IsDead())
        {
            return;
        }


        CheckGround();


        if (player == null)
        {
            FindPlayer();
        }


        switch (currentState)
        {
            case EnemyState.Search:

                UpdateSearch();
                break;


            case EnemyState.EngageJump:

                UpdateEngageJump();
                break;


            case EnemyState.Chase:

                UpdateChase();
                break;


            case EnemyState.ChargeAttack:

                UpdateAttackCharge();
                break;


            case EnemyState.AttackJump:

                UpdateAttackJump();
                break;


            case EnemyState.AttackHit:

                UpdateAttackResult();
                break;


            case EnemyState.AttackMiss:

                UpdateAttackResult();
                break;


            case EnemyState.Cooldown:

                UpdateCooldown();
                break;
        }
    }


    private void FixedUpdate()
    {
        if (IsDead())
        {
            return;
        }


        switch (currentState)
        {
            case EnemyState.Search:

                MoveSearch();
                break;


            case EnemyState.Chase:

                MoveTowardsPlayer();
                break;


            case EnemyState.WallRetreat:

                MoveWallRetreat();
                break;


            case EnemyState.WallWait:

                UpdateWallWait();
                break;


            case EnemyState.AttackJump:

                if (wallJumpAttack)
                {
                    rb.linearVelocity = new Vector2(
                        lockedAttackDirection * attackHorizontalSpeed,
                        rb.linearVelocity.y
                    );
                }
                break;


            case EnemyState.ChargeAttack:

                StopHorizontalMovement();
                break;


            case EnemyState.AttackHit:

                StopHorizontalMovement();
                break;


            case EnemyState.AttackMiss:

                StopHorizontalMovement();
                break;


            case EnemyState.Cooldown:

                StopHorizontalMovement();
                break;
        }


        ApplyJumpGravity();
    }


    // =====================================================
    // DEATH
    // =====================================================

    private bool IsDead()
    {
        return
            deathController != null &&
            deathController.DeathStarted;
    }


    // =====================================================
    // STATE
    // =====================================================

    private void SetState(
        EnemyState newState
    )
    {
        if (IsDead())
        {
            return;
        }


        currentState =
            newState;
    }


    // =====================================================
    // PLAYER
    // =====================================================

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag(
                playerTag
            );


        if (playerObject != null)
        {
            player =
                playerObject.transform;
        }
    }


    // =====================================================
    // SEARCH
    // =====================================================

    private void EnterSearch()
    {
        if (IsDead())
        {
            return;
        }


        wallJumpAttack = false;

        SetState(
            EnemyState.Search
        );


        rb.gravityScale =
            normalGravityScale;


        attackHasLeftGround =
            false;

        engageHasLeftGround =
            false;

        attackHitPlayer =
            false;


        UpdateFacing(
            searchDirection
        );
    }


    private void UpdateSearch()
    {
        if (player == null)
        {
            return;
        }


        Vector2 enemyPosition =
            transform.position;


        Vector2 playerPosition =
            player.position;


        Vector2 directionToPlayer =
            playerPosition -
            enemyPosition;


        // =================================================
        // PLAYER BELOW
        // =================================================

        if (directionToPlayer.y < 0f)
        {
            return;
        }


        // =================================================
        // UPPER HALF-CIRCLE
        // =================================================

        float distanceSquared =
            directionToPlayer.sqrMagnitude;


        float detectionDistanceSquared =
            detectionDistance *
            detectionDistance;


        if (
            distanceSquared <=
            detectionDistanceSquared
        )
        {
            StartEngageJump();
        }
    }


    private void MoveSearch()
    {
        /*
         * Le mob continue dans sa direction
         * jusqu'à rencontrer un mur de patrouille.
         */
        rb.linearVelocity =
            new Vector2(
                searchDirection *
                searchMoveSpeed,

                rb.linearVelocity.y
            );


        UpdateFacing(
            searchDirection
        );
    }


    // =====================================================
    // PATROL WALL
    // =====================================================

    private bool IsPatrolWall(
        GameObject touchedObject
    )
    {
        if (touchedObject == null)
        {
            return false;
        }


        if (
            touchedObject.CompareTag(
                patrolWallTag
            )
        )
        {
            return true;
        }


        Transform current =
            touchedObject.transform.parent;


        while (current != null)
        {
            if (
                current.CompareTag(
                    patrolWallTag
                )
            )
            {
                return true;
            }


            current =
                current.parent;
        }


        return false;
    }


    private Transform GetPatrolWallTransform(
        GameObject touchedObject
    )
    {
        if (touchedObject == null)
        {
            return null;
        }


        Transform current =
            touchedObject.transform;


        while (current != null)
        {
            if (
                current.CompareTag(
                    patrolWallTag
                )
            )
            {
                return current;
            }


            current =
                current.parent;
        }


        return null;
    }


    private void HandlePatrolWall(
        GameObject patrolWall,
        Collider2D wallCollider
    )
    {
        if (patrolWall == null)
        {
            return;
        }


        Transform wallTransform =
            GetPatrolWallTransform(
                patrolWall
            );


        if (wallTransform == null)
        {
            return;
        }


        if (wallJumpAttack)
        {
            return;
        }

        if (enableWallJumpAttack && currentState == EnemyState.Chase)
        {
            float contactX = wallCollider != null
                ? wallCollider.bounds.center.x
                : wallTransform.position.x;

            // Ignore un mur deja situe derriere l'ennemi.
            if ((contactX - rb.position.x) * currentFacingDirection < -0.01f)
            {
                return;
            }

            StartWallRetreat();
            return;
        }

        float wallX =
            wallTransform.position.x;


        float enemyX =
            transform.position.x;


        // =================================================
        // WALL ON RIGHT
        // =================================================

        if (
            wallX >
            enemyX + 0.01f
        )
        {
            searchDirection =
                -1;
        }

        // =================================================
        // WALL ON LEFT
        // =================================================

        else if (
            wallX <
            enemyX - 0.01f
        )
        {
            searchDirection =
                1;
        }

        // =================================================
        // SAME CENTER
        // =================================================

        else
        {
            if (
                rb.linearVelocity.x >
                0.01f
            )
            {
                searchDirection =
                    -1;
            }
            else if (
                rb.linearVelocity.x <
                -0.01f
            )
            {
                searchDirection =
                    1;
            }
        }


        // =================================================
        // SEARCH MOVEMENT
        // =================================================

        if (
            currentState ==
            EnemyState.Search
        )
        {
            rb.linearVelocity =
                new Vector2(
                    searchDirection *
                    searchMoveSpeed,

                    rb.linearVelocity.y
                );


            UpdateFacing(
                searchDirection
            );
        }
    }


    // =====================================================
    // WALL RETREAT
    // =====================================================

    private void StartWallRetreat()
    {
        if (IsDead() || currentState != EnemyState.Chase)
        {
            return;
        }

        wallJumpAttack = true;
        wallAttackDirection = currentFacingDirection;
        wallRetreatStartX = rb.position.x;
        wallRetreatElapsed = 0f;
        wallAttackElapsed = 0f;

        SetState(EnemyState.WallRetreat);
        StopHorizontalMovement();
        UpdateFacing(-wallAttackDirection);
    }


    private void MoveWallRetreat()
    {
        float travelled = (wallRetreatStartX - rb.position.x) * wallAttackDirection;
        float remaining = Mathf.Max(0f, wallRetreatDistance - travelled);
        float speed = Mathf.Max(0.01f, wallRetreatSpeed);
        float maxRetreatTime = wallRetreatDistance / speed + 0.35f;

        // Le delai de securite evite de rester bloque par un second mur.
        if (remaining <= 0.01f || wallRetreatElapsed >= maxRetreatTime)
        {
            StartWallWait();
            return;
        }

        wallRetreatElapsed += Time.fixedDeltaTime;
        float stepSpeed = Mathf.Min(speed, remaining / Time.fixedDeltaTime);

        rb.linearVelocity = new Vector2(
            -wallAttackDirection * stepSpeed,
            rb.linearVelocity.y
        );
    }


    private void StartWallWait()
    {
        if (IsDead()) return;

        StopHorizontalMovement();
        lockedAttackDirection = wallAttackDirection;
        UpdateFacing(lockedAttackDirection);
        wallWaitTimer = Mathf.Max(0f, preJumpDelay);
        SetState(EnemyState.WallWait);

        if (wallWaitTimer <= 0f)
            StartAttackCharge();
    }


    private void UpdateWallWait()
    {
        StopHorizontalMovement();
        UpdateFacing(lockedAttackDirection);
        wallWaitTimer -= Time.fixedDeltaTime;

        if (wallWaitTimer <= 0f)
            StartAttackCharge();
    }


    private void FinishWallAttack()
    {
        StopHorizontalMovement();
        searchDirection = wallAttackDirection > 0f ? 1 : -1;
        EnterSearch();
    }


    private bool WallAttackHasLanded()
    {
        wallAttackElapsed += Time.deltaTime;

        if (!isGrounded)
        {
            attackHasLeftGround = true;
        }

        // Secours si le groundCheck est reste en contact avec le mur.
        float landingTimeout = 2f * attackTimeToJumpApex + 0.2f;

        return isGrounded && rb.linearVelocity.y <= 0.1f &&
            (attackHasLeftGround || (wallAttackElapsed >= landingTimeout &&
                Mathf.Abs(rb.linearVelocity.y) <= 0.1f));
    }


    // =====================================================
    // ENGAGE JUMP
    // =====================================================

    private void StartEngageJump()
    {
        if (IsDead())
        {
            return;
        }


        SetState(
            EnemyState.EngageJump
        );


        engageHasLeftGround =
            false;


        rb.linearVelocity =
            Vector2.zero;


        float engageGravity =
            (
                engageJumpSpeed *
                engageJumpSpeed
            )
            /
            (
                2f *
                engageJumpHeight
            );


        engageGravityScale =
            engageGravity /
            Mathf.Abs(
                Physics2D.gravity.y
            );


        rb.gravityScale =
            engageGravityScale;


        rb.linearVelocity =
            new Vector2(
                0f,
                engageJumpSpeed
            );
    }


    private void UpdateEngageJump()
    {
        if (!isGrounded)
        {
            engageHasLeftGround =
                true;
        }


        if (
            engageHasLeftGround &&
            isGrounded &&
            rb.linearVelocity.y <= 0.1f
        )
        {
            EnterChase();
        }
    }


    // =====================================================
    // CHASE
    // =====================================================

    private void EnterChase()
    {
        if (IsDead())
        {
            return;
        }


        SetState(
            EnemyState.Chase
        );


        chaseElapsedTime = 0f;


        rb.gravityScale =
            normalGravityScale;
    }


    private void UpdateChase()
    {
        if (player == null)
        {
            EnterSearch();
            return;
        }


        chaseElapsedTime += Time.deltaTime;

        if (chaseElapsedTime >= maxChaseDuration)
        {
            StartCooldown();
            return;
        }


        float horizontalDistance =
            Mathf.Abs(
                player.position.x -
                transform.position.x
            );


        if (
            horizontalDistance <=
            attackStartDistance
        )
        {
            StartAttackCharge();
        }
    }


    private void MoveTowardsPlayer()
    {
        if (player == null)
        {
            return;
        }


        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );


        if (
            Mathf.Abs(direction) <
            0.01f
        )
        {
            direction =
                searchDirection;
        }


        rb.linearVelocity =
            new Vector2(
                direction *
                chaseMoveSpeed,

                rb.linearVelocity.y
            );


        UpdateFacing(
            direction
        );
    }


    // =====================================================
    // ATTACK CHARGE
    // =====================================================

    private void StartAttackCharge()
    {
        if (IsDead())
        {
            return;
        }


        SetState(
            EnemyState.ChargeAttack
        );


        attackChargeTimer =
            attackChargeTime;


        // Capture la direction une seule fois, au debut de la charge.
        lockedAttackDirection = wallJumpAttack
            ? wallAttackDirection
            : currentFacingDirection;

        if (!wallJumpAttack && player != null)
        {
            float horizontalOffset = player.position.x - transform.position.x;

            if (Mathf.Abs(horizontalOffset) > 0.01f)
            {
                lockedAttackDirection = Mathf.Sign(horizontalOffset);
            }
        }

        UpdateFacing(lockedAttackDirection);


        StopHorizontalMovement();
    }


    private void UpdateAttackCharge()
    {
        StopHorizontalMovement();


        // Ne suit plus la position du joueur pendant la charge.
        UpdateFacing(lockedAttackDirection);


        attackChargeTimer -=
            Time.deltaTime;


        if (
            attackChargeTimer <= 0f
        )
        {
            StartAttackJump();
        }
    }


    // =====================================================
    // ATTACK JUMP
    // =====================================================

    private void StartAttackJump()
    {
        if (IsDead())
        {
            return;
        }


        SetState(
            EnemyState.AttackJump
        );


        attackHasLeftGround =
            false;


        attackHitPlayer =
            false;


        rb.gravityScale =
            attackGravityScale;


        // Le saut utilise la direction verrouillee au debut de la charge.
        float direction =
            lockedAttackDirection;


        UpdateFacing(
            direction
        );


        rb.linearVelocity =
            new Vector2(
                direction *
                attackHorizontalSpeed,

                attackJumpVelocity
            );
    }


    private void UpdateAttackJump()
    {
        if (wallJumpAttack)
        {
            if (WallAttackHasLanded())
            {
                FinishWallAttack();
            }
            return;
        }

        if (!isGrounded)
        {
            attackHasLeftGround =
                true;
        }


        if (
            attackHasLeftGround &&
            isGrounded &&
            rb.linearVelocity.y <= 0.1f
        )
        {
            if (!attackHitPlayer)
            {
                StartAttackMiss();
            }
        }
    }


    // =====================================================
    // ATTACK HIT
    // =====================================================

    private void StartAttackHit()
    {
        if (IsDead())
        {
            return;
        }


        if (
            currentState !=
            EnemyState.AttackJump
        )
        {
            return;
        }


        attackHitPlayer =
            true;


        SetState(
            EnemyState.AttackHit
        );


        attackResultTimer =
            attackResultDisplayTime;


        StopHorizontalMovement();


        rb.gravityScale =
            normalGravityScale;
    }


    // =====================================================
    // ATTACK MISS
    // =====================================================

    private void StartAttackMiss()
    {
        if (IsDead())
        {
            return;
        }


        if (
            currentState !=
            EnemyState.AttackJump
        )
        {
            return;
        }


        SetState(
            EnemyState.AttackMiss
        );


        attackResultTimer =
            attackResultDisplayTime;


        StopHorizontalMovement();


        rb.gravityScale =
            normalGravityScale;
    }


    // =====================================================
    // ATTACK RESULT
    // =====================================================

    private void UpdateAttackResult()
    {
        if (wallJumpAttack)
        {
            if (WallAttackHasLanded())
            {
                FinishWallAttack();
            }
            return;
        }

        if (!isGrounded)
        {
            return;
        }


        StopHorizontalMovement();


        attackResultTimer -=
            Time.deltaTime;


        if (
            attackResultTimer <= 0f
        )
        {
            StartCooldown();
        }
    }


    // =====================================================
    // COOLDOWN
    // =====================================================

    private void StartCooldown()
    {
        if (IsDead())
        {
            return;
        }


        SetState(
            EnemyState.Cooldown
        );


        cooldownTimer =
            cooldownTime;


        rb.gravityScale =
            normalGravityScale;


        StopHorizontalMovement();
    }


    private void UpdateCooldown()
    {
        StopHorizontalMovement();


        cooldownTimer -=
            Time.deltaTime;


        if (
            cooldownTimer <= 0f
        )
        {
            EnterSearch();
        }
    }


    // =====================================================
    // GRAVITY
    // =====================================================

    private void ApplyJumpGravity()
    {
        if (
            currentState ==
            EnemyState.EngageJump
        )
        {
            rb.gravityScale =
                engageGravityScale;

            return;
        }


        if (
            currentState ==
            EnemyState.AttackJump
        )
        {
            if (
                rb.linearVelocity.y < 0f
            )
            {
                rb.gravityScale =
                    attackGravityScale *
                    attackFallMultiplier;
            }
            else
            {
                rb.gravityScale =
                    attackGravityScale;
            }


            return;
        }


        rb.gravityScale =
            normalGravityScale;
    }


    // =====================================================
    // COLLISIONS
    // =====================================================

    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (IsDead())
        {
            return;
        }


        CheckPlayerHit(
            collision.gameObject
        );


        if (
            IsPatrolWall(
                collision.gameObject
            )
        )
        {
            HandlePatrolWall(
                collision.gameObject,
                collision.collider
            );
        }
    }


    private void OnCollisionStay2D(
        Collision2D collision
    )
    {
        if (IsDead())
        {
            return;
        }


        if (
            IsPatrolWall(
                collision.gameObject
            )
        )
        {
            HandlePatrolWall(
                collision.gameObject,
                collision.collider
            );
        }
    }


    private void OnTriggerEnter2D(
        Collider2D collision
    )
    {
        if (IsDead())
        {
            return;
        }


        CheckPlayerHit(
            collision.gameObject
        );


        if (
            IsPatrolWall(
                collision.gameObject
            )
        )
        {
            HandlePatrolWall(
                collision.gameObject,
                collision
            );
        }
    }


    private void OnTriggerStay2D(
        Collider2D collision
    )
    {
        if (IsDead())
        {
            return;
        }


        if (
            IsPatrolWall(
                collision.gameObject
            )
        )
        {
            HandlePatrolWall(
                collision.gameObject,
                collision
            );
        }
    }


    // =====================================================
    // PLAYER HIT
    // =====================================================

    private void CheckPlayerHit(
        GameObject touchedObject
    )
    {
        if (
            currentState !=
            EnemyState.AttackJump
        )
        {
            return;
        }


        if (touchedObject == null)
        {
            return;
        }


        bool isPlayer =
            touchedObject.CompareTag(
                playerTag
            );


        if (!isPlayer)
        {
            Transform root =
                touchedObject.transform.root;


            if (root != null)
            {
                isPlayer =
                    root.CompareTag(
                        playerTag
                    );
            }
        }


        if (isPlayer)
        {
            StartAttackHit();
        }
    }


    // =====================================================
    // GROUND
    // =====================================================

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded =
                false;

            return;
        }


        isGrounded =
            Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            );
    }


    // =====================================================
    // JUMP CALCULATION
    // =====================================================

    private void CalculateJumpValues()
    {
        float attackGravity =
            (
                2f *
                attackJumpHeight
            )
            /
            Mathf.Pow(
                attackTimeToJumpApex,
                2f
            );


        attackJumpVelocity =
            attackGravity *
            attackTimeToJumpApex;


        attackGravityScale =
            attackGravity /
            Mathf.Abs(
                Physics2D.gravity.y
            );
    }


    // =====================================================
    // MOVEMENT
    // =====================================================

    private void StopHorizontalMovement()
    {
        rb.linearVelocity =
            new Vector2(
                0f,
                rb.linearVelocity.y
            );
    }


    // =====================================================
    // FACING
    // =====================================================

    private void UpdateFacing(
        float direction
    )
    {
        if (
            visualTransform == null ||
            Mathf.Abs(direction) <
            0.01f
        )
        {
            return;
        }


        currentFacingDirection = Mathf.Sign(direction);


        Vector3 scale =
            visualTransform.localScale;


        float absoluteX =
            Mathf.Abs(
                scale.x
            );


        bool shouldFaceRight =
            direction > 0f;


        if (spriteFacesRight)
        {
            scale.x =
                shouldFaceRight
                    ? absoluteX
                    : -absoluteX;
        }
        else
        {
            scale.x =
                shouldFaceRight
                    ? -absoluteX
                    : absoluteX;
        }


        visualTransform.localScale =
            scale;
    }


    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        searchMoveSpeed =
            Mathf.Max(
                0f,
                searchMoveSpeed
            );


        detectionDistance =
            Mathf.Max(
                0.1f,
                detectionDistance
            );


        engageJumpHeight =
            Mathf.Max(
                0.1f,
                engageJumpHeight
            );


        engageJumpSpeed =
            Mathf.Max(
                0.1f,
                engageJumpSpeed
            );


        chaseMoveSpeed =
            Mathf.Max(
                0f,
                chaseMoveSpeed
            );


        maxChaseDuration =
            Mathf.Max(
                0f,
                maxChaseDuration
            );


        attackStartDistance =
            Mathf.Max(
                0.1f,
                attackStartDistance
            );


        attackChargeTime =
            Mathf.Max(
                0f,
                attackChargeTime
            );


        attackJumpHeight =
            Mathf.Max(
                0.1f,
                attackJumpHeight
            );


        attackTimeToJumpApex =
            Mathf.Max(
                0.05f,
                attackTimeToJumpApex
            );


        attackHorizontalSpeed =
            Mathf.Max(
                0f,
                attackHorizontalSpeed
            );


        attackFallMultiplier =
            Mathf.Max(
                1f,
                attackFallMultiplier
            );


        attackResultDisplayTime =
            Mathf.Max(
                0f,
                attackResultDisplayTime
            );


        cooldownTime =
            Mathf.Max(
                0f,
                cooldownTime
            );


        groundCheckRadius =
            Mathf.Max(
                0.01f,
                groundCheckRadius
            );


        wallRetreatDistance = Mathf.Max(0f, wallRetreatDistance);
        wallRetreatSpeed = Mathf.Max(0.01f, wallRetreatSpeed);
        preJumpDelay = Mathf.Max(0f, preJumpDelay);

        if (Application.isPlaying)
        {
            CalculateJumpValues();
        }
    }


    // =====================================================
    // GIZMOS
    // =====================================================

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
        {
            return;
        }


        DrawUpperDetectionArc();


        Gizmos.DrawWireSphere(
            transform.position,
            attackStartDistance
        );


        if (groundCheck != null)
        {
            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }
    }


    // =====================================================
    // DETECTION GIZMO
    // =====================================================

    private void DrawUpperDetectionArc()
    {
        int segments =
            32;


        Vector3 center =
            transform.position;


        Vector3 previousPoint =
            center +
            Vector3.left *
            detectionDistance;


        for (
            int i = 1;
            i <= segments;
            i++
        )
        {
            float progress =
                i /
                (float)segments;


            float angle =
                Mathf.Lerp(
                    180f,
                    0f,
                    progress
                );


            float radians =
                angle *
                Mathf.Deg2Rad;


            Vector3 currentPoint =
                center +
                new Vector3(
                    Mathf.Cos(radians) *
                    detectionDistance,

                    Mathf.Sin(radians) *
                    detectionDistance,

                    0f
                );


            Gizmos.DrawLine(
                previousPoint,
                currentPoint
            );


            previousPoint =
                currentPoint;
        }


        Gizmos.DrawLine(
            center +
            Vector3.left *
            detectionDistance,

            center +
            Vector3.right *
            detectionDistance
        );
    }
}