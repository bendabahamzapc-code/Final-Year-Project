using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public class DestructibleDamageEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Transform shakeTarget;
    [SerializeField] private SpriteRenderer sortingReference;

    [Header("Health Detection")]
    [SerializeField] private string healthMemberOverride = "";

    [Header("Damage Shake")]
    [SerializeField] private float shakeDuration = 0.15f;
    [SerializeField] private Vector2 shakeStrength = new Vector2(0.08f, 0.05f);
    [SerializeField] private float shakeFrequency = 35f;
    [SerializeField] private bool decreaseShakeOverTime = true;

    [Header("Particle Sprites")]
    [SerializeField] private Sprite[] particleSprites;
    [SerializeField] private bool randomizeParticleSprites = true;

    [Header("Particle Spawn Points")]
    [SerializeField] private Transform[] particleSpawnPoints;
    [SerializeField] private bool randomizeSpawnPoints = true;
    [SerializeField] private bool useSpawnPointDirection = true;

    [Header("Particle Amount")]
    [SerializeField] private int hitParticleCount = 4;
    [SerializeField] private int destructionParticleCount = 10;

    [Header("Particle Physics")]
    [SerializeField] private Vector2 defaultLaunchDirection = Vector2.up;

    [Range(0f, 360f)]
    [SerializeField] private float launchSpreadAngle = 100f;

    [SerializeField] private float minimumLaunchSpeed = 2.5f;
    [SerializeField] private float maximumLaunchSpeed = 5f;
    [SerializeField] private float particleGravityScale = 2.5f;
    [SerializeField] private float particleMass = 0.15f;
    [SerializeField] private float minimumAngularVelocity = -400f;
    [SerializeField] private float maximumAngularVelocity = 400f;

    [Header("Trajectory Preview")]
    [SerializeField] private bool showTrajectoryPreview = true;

    [Tooltip("Durée simulée de la trajectoire dans la Scene.")]
    [SerializeField] private float trajectoryPreviewDuration = 1.5f;

    [Tooltip("Précision des courbes affichées.")]
    [Range(5, 60)]
    [SerializeField] private int trajectoryPreviewSteps = 25;

    [Tooltip("Nombre de directions affichées dans le cône de dispersion.")]
    [Range(1, 9)]
    [SerializeField] private int trajectoryPreviewLines = 5;

    [SerializeField] private bool showMinimumSpeedTrajectory = true;
    [SerializeField] private bool showMaximumSpeedTrajectory = true;

    [Header("Particle Collision")]
    [Range(0.1f, 1f)]
    [SerializeField] private float colliderSizeMultiplier = 0.65f;

    [Range(0f, 1f)]
    [SerializeField] private float particleBounciness = 0.35f;

    [Range(0f, 1f)]
    [SerializeField] private float particleFriction = 0.45f;

    [SerializeField] private string debrisLayerName = "Debris";

    [Header("Particle Visual")]
    [SerializeField] private float minimumParticleScale = 0.5f;
    [SerializeField] private float maximumParticleScale = 1f;
    [SerializeField] private float particleLifetime = 1.5f;
    [SerializeField] private bool fadeParticles = true;

    [Range(0f, 1f)]
    [SerializeField] private float particleFadeStart = 0.75f;

    [SerializeField] private int particleSortingOrderOffset = 1;
    [SerializeField] private Material particleMaterial;

    [Header("Destruction Animation")]
    [SerializeField] private GameObject destructionAnimationPrefab;
    [SerializeField] private Transform destructionAnimationSpawnPoint;
    [SerializeField] private float destructionAnimationLifetime = 1f;

    [Header("Coin Drop Settings")]
    [SerializeField] private bool dropCoin = false;
    [SerializeField] private bool dropCoinsOnHit = false;
    [SerializeField, Min(1)] private int coinsPerHit = 1;
    [Tooltip("0 = aucune limite. La limite inclut les pieces de destruction.")]
    [SerializeField, Min(0)] private int maximumCoinsPerObject = 0;
    private int spawnedCoinCount;
    [SerializeField] private CoinPickup coinPrefab;
    [SerializeField, Min(1)] private int coinAmount = 1;
    [SerializeField] private float spawnOffsetY = 0.2f;
    [Header("Coin Trajectory On Destruction (world offsets)")]
    [SerializeField] private Vector2 coinControlA = new Vector2(0f, 1.5f);
    [SerializeField] private Vector2 coinControlB = new Vector2(0.8f, 1.5f);
    [SerializeField] private Vector2 coinEnd = new Vector2(0.8f, -0.2f);
    [SerializeField, Min(0.02f)] private float coinPathDuration = 0.65f;
    [SerializeField, Min(0.01f)] private float coinDescentSpeed = 3f;
    [SerializeField, Min(0f)] private float coinMaxDescent = 20f;
    [SerializeField] private LayerMask coinSceneryLayers;
    [SerializeField] private bool showCoinTrajectory = true;
    [SerializeField] private bool coinContinueUntilGround = true;
    [SerializeField, Min(0.01f)] private float coinContinuationSpeed = 3f;
    [SerializeField, Min(0f)] private float coinMaxContinuationDistance = 20f;

    [Header("Coin Trajectory On Hit (world offsets)")]
    [SerializeField] private Vector2 hitCoinSpawnOffset = new Vector2(0f, 0.2f);
    [SerializeField] private Vector2 hitCoinControlA = new Vector2(0f, 0.8f);
    [SerializeField] private Vector2 hitCoinControlB = new Vector2(-0.8f, 0.8f);
    [SerializeField] private Vector2 hitCoinEnd = new Vector2(-0.8f, -0.2f);
    [SerializeField, Min(0.02f)] private float hitCoinPathDuration = 0.45f;
    [SerializeField, Min(0.01f)] private float hitCoinDescentSpeed = 3f;
    [SerializeField, Min(0f)] private float hitCoinMaxDescent = 20f;
    [SerializeField] private bool showHitCoinTrajectory = true;
    [SerializeField] private bool hitCoinContinueUntilGround = true;
    [SerializeField, Min(0.01f)] private float hitCoinContinuationSpeed = 3f;
    [SerializeField, Min(0f)] private float hitCoinMaxContinuationDistance = 20f;

    [Serializable]
    private class HitCoinTrajectory
    {
        public Vector2 spawnOffset = new Vector2(0f, 0.2f);
        public Vector2 controlA = new Vector2(0f, 0.8f);
        public Vector2 controlB = new Vector2(-0.8f, 0.8f);
        public Vector2 end = new Vector2(-0.8f, -0.2f);
        [Min(0.02f)] public float pathDuration = 0.45f;
        [Min(0.01f)] public float descentSpeed = 3f;
        [Min(0f)] public float maxDescent = 20f;
        public bool continueUntilGround = true;
        [Min(0.01f)] public float continuationSpeed = 3f;
        [Min(0f)] public float maxContinuationDistance = 20f;
    }

    [Header("Random Hit Coin Trajectories")]
    [Tooltip("Empty array uses the original hit trajectory. Each entry is used once per shuffled cycle.")]
    [SerializeField] private HitCoinTrajectory[] hitCoinTrajectories;
    private readonly System.Collections.Generic.List<int> remainingHitPaths = new System.Collections.Generic.List<int>();
    private int lastHitPath = -1;

    private HitCoinTrajectory NextHitCoinTrajectory()
    {
        if (hitCoinTrajectories == null || hitCoinTrajectories.Length == 0)
            return null;

        if (remainingHitPaths.Count == 0)
        {
            for (int i = 0; i < hitCoinTrajectories.Length; i++)
                if (hitCoinTrajectories[i] != null) remainingHitPaths.Add(i);

            for (int i = remainingHitPaths.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int temp = remainingHitPaths[i];
                remainingHitPaths[i] = remainingHitPaths[j];
                remainingHitPaths[j] = temp;
            }
            int last = remainingHitPaths.Count - 1;
            if (last > 0 && remainingHitPaths[last] == lastHitPath)
            {
                int j = UnityEngine.Random.Range(0, last);
                remainingHitPaths[last] = remainingHitPaths[j];
                remainingHitPaths[j] = lastHitPath;
            }
        }
        if (remainingHitPaths.Count == 0) return null;
        int index = remainingHitPaths.Count - 1;
        lastHitPath = remainingHitPaths[index];
        remainingHitPaths.RemoveAt(index);
        return hitCoinTrajectories[lastHitPath];
    }

    private Coroutine shakeCoroutine;
    private Vector3 shakeRestLocalPosition;

    private FieldInfo healthField;
    private PropertyInfo healthProperty;

    private float lastKnownHealth;
    private bool healthInitialized;
    private bool deathEffectsPlayed;


    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        if (sortingReference == null)
            sortingReference = GetComponentInChildren<SpriteRenderer>();

        if (shakeTarget != null)
            shakeRestLocalPosition = shakeTarget.localPosition;

        CacheHealthReader();
    }


    private void Start()
    {
        if (TryReadHealth(out float health))
        {
            lastKnownHealth = health;
            healthInitialized = true;
        }
    }


    private void LateUpdate()
    {
        if (!TryReadHealth(out float health))
            return;

        if (!healthInitialized)
        {
            lastKnownHealth = health;
            healthInitialized = true;
            return;
        }

        if (health < lastKnownHealth)
        {
            PlayDamageEffects();

            // Le coup fatal utilise uniquement le drop de destruction.
            if (health > 0f && dropCoinsOnHit)
                SpawnCoins(coinsPerHit, true);

            if (health <= 0f)
                PlayDestructionEffects();
        }

        lastKnownHealth = health;
    }


    private void OnDestroy()
    {
        if (!Application.isPlaying || deathEffectsPlayed)
            return;

        if (TryReadHealth(out float health) && health <= 0f)
            PlayDestructionEffects();
    }


    // =====================================================
    // HEALTH
    // =====================================================

    private void CacheHealthReader()
    {
        if (enemyHealth == null)
            return;

        Type type = enemyHealth.GetType();

        BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        if (!string.IsNullOrWhiteSpace(healthMemberOverride))
        {
            if (TryFindHealthMember(type, healthMemberOverride, flags))
                return;
        }

        string[] possibleNames =
        {
            "CurrentHealth",
            "currentHealth",
            "Health",
            "health",
            "CurrentHP",
            "currentHP",
            "HP",
            "hp"
        };

        foreach (string name in possibleNames)
        {
            if (TryFindHealthMember(type, name, flags))
                return;
        }

        Debug.LogWarning(
            "DestructibleDamageEffects : impossible de trouver les PV dans EnemyHealth.",
            this
        );
    }


    private bool TryFindHealthMember(
        Type type,
        string memberName,
        BindingFlags flags
    )
    {
        PropertyInfo property =
            type.GetProperty(memberName, flags);

        if (
            property != null &&
            property.CanRead &&
            IsNumericType(property.PropertyType)
        )
        {
            healthProperty = property;
            healthField = null;

            return true;
        }

        FieldInfo field =
            type.GetField(memberName, flags);

        if (
            field != null &&
            IsNumericType(field.FieldType)
        )
        {
            healthField = field;
            healthProperty = null;

            return true;
        }

        return false;
    }


    private bool TryReadHealth(out float health)
    {
        health = 0f;

        if (ReferenceEquals(enemyHealth, null))
            return false;

        try
        {
            object value;

            if (healthProperty != null)
                value = healthProperty.GetValue(enemyHealth);
            else if (healthField != null)
                value = healthField.GetValue(enemyHealth);
            else
                return false;

            health = Convert.ToSingle(value);

            return true;
        }
        catch
        {
            return false;
        }
    }


    private bool IsNumericType(Type type)
    {
        return
            type == typeof(int) ||
            type == typeof(float) ||
            type == typeof(double) ||
            type == typeof(long) ||
            type == typeof(short);
    }


    // =====================================================
    // DAMAGE
    // =====================================================

    private void PlayDamageEffects()
    {
        StartShake();
        SpawnParticles(hitParticleCount);
    }


    // =====================================================
    // SHAKE
    // =====================================================

    private void StartShake()
    {
        if (shakeTarget == null)
            return;

        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeTarget.localPosition = shakeRestLocalPosition;
        }

        shakeRestLocalPosition = shakeTarget.localPosition;

        shakeCoroutine =
            StartCoroutine(ShakeRoutine());
    }


    private IEnumerator ShakeRoutine()
    {
        float elapsed = 0f;

        float seedX =
            UnityEngine.Random.Range(0f, 1000f);

        float seedY =
            UnityEngine.Random.Range(0f, 1000f);

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                shakeDuration > 0f
                    ? Mathf.Clamp01(elapsed / shakeDuration)
                    : 1f;

            float strength =
                decreaseShakeOverTime
                    ? 1f - progress
                    : 1f;

            float noiseTime =
                elapsed * shakeFrequency;

            float x =
                Mathf.PerlinNoise(seedX, noiseTime) * 2f - 1f;

            float y =
                Mathf.PerlinNoise(seedY, noiseTime) * 2f - 1f;

            shakeTarget.localPosition =
                shakeRestLocalPosition +
                new Vector3(
                    x * shakeStrength.x * strength,
                    y * shakeStrength.y * strength,
                    0f
                );

            yield return null;
        }

        shakeTarget.localPosition =
            shakeRestLocalPosition;

        shakeCoroutine = null;
    }


    private void OnDisable()
    {
        if (shakeTarget == null)
            return;

        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }

        shakeTarget.localPosition =
            shakeRestLocalPosition;
    }


    // =====================================================
    // PARTICLES
    // =====================================================

    private void SpawnParticles(int amount)
    {
        if (
            amount <= 0 ||
            particleSprites == null ||
            particleSprites.Length == 0
        )
            return;

        for (int i = 0; i < amount; i++)
        {
            Sprite sprite =
                GetParticleSprite(i);

            if (sprite == null)
                continue;

            Transform spawnPoint =
                GetParticleSpawnPoint(i);

            Vector3 spawnPosition =
                spawnPoint != null
                    ? spawnPoint.position
                    : transform.position;

            Vector2 direction =
                GetLaunchDirection(spawnPoint);

            CreateParticle(
                sprite,
                spawnPosition,
                direction
            );
        }
    }


    private Sprite GetParticleSprite(int index)
    {
        if (randomizeParticleSprites)
        {
            return particleSprites[
                UnityEngine.Random.Range(
                    0,
                    particleSprites.Length
                )
            ];
        }

        return particleSprites[
            index % particleSprites.Length
        ];
    }


    private Transform GetParticleSpawnPoint(int index)
    {
        if (
            particleSpawnPoints == null ||
            particleSpawnPoints.Length == 0
        )
            return null;

        if (randomizeSpawnPoints)
        {
            return particleSpawnPoints[
                UnityEngine.Random.Range(
                    0,
                    particleSpawnPoints.Length
                )
            ];
        }

        return particleSpawnPoints[
            index % particleSpawnPoints.Length
        ];
    }


    private Vector2 GetLaunchDirection(
        Transform spawnPoint
    )
    {
        Vector2 direction;

        if (
            useSpawnPointDirection &&
            spawnPoint != null
        )
        {
            direction = spawnPoint.up;
        }
        else
        {
            direction = defaultLaunchDirection;
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.up;

        float angle =
            UnityEngine.Random.Range(
                -launchSpreadAngle * 0.5f,
                launchSpreadAngle * 0.5f
            );

        return
            Quaternion.Euler(
                0f,
                0f,
                angle
            ) *
            direction.normalized;
    }


    // =====================================================
    // PHYSICAL DEBRIS
    // =====================================================

    private void CreateParticle(
        Sprite sprite,
        Vector3 position,
        Vector2 direction
    )
    {
        GameObject particle =
            new GameObject(
                "Destructible Debris"
            );

        particle.transform.position =
            position;


        // Layer
        int debrisLayer =
            LayerMask.NameToLayer(
                debrisLayerName
            );

        if (debrisLayer >= 0)
            particle.layer = debrisLayer;


        // Sprite
        SpriteRenderer renderer =
            particle.AddComponent<SpriteRenderer>();

        renderer.sprite =
            sprite;

        if (sortingReference != null)
        {
            renderer.sortingLayerID =
                sortingReference.sortingLayerID;

            renderer.sortingOrder =
                sortingReference.sortingOrder +
                particleSortingOrderOffset;
        }

        if (particleMaterial != null)
            renderer.sharedMaterial = particleMaterial;


        // Scale
        float randomScale =
            UnityEngine.Random.Range(
                minimumParticleScale,
                maximumParticleScale
            );

        particle.transform.localScale =
            Vector3.one * randomScale;


        // Collider
        BoxCollider2D debrisCollider =
            particle.AddComponent<BoxCollider2D>();

        debrisCollider.size =
            sprite.bounds.size *
            colliderSizeMultiplier;

        debrisCollider.offset =
            sprite.bounds.center;


        // Physics Material
        PhysicsMaterial2D physicsMaterial =
            new PhysicsMaterial2D();

        physicsMaterial.bounciness =
            particleBounciness;

        physicsMaterial.friction =
            particleFriction;

        debrisCollider.sharedMaterial =
            physicsMaterial;


        // Rigidbody
        Rigidbody2D body =
            particle.AddComponent<Rigidbody2D>();

        body.gravityScale =
            particleGravityScale;

        body.mass =
            particleMass;

        body.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        body.interpolation =
            RigidbodyInterpolation2D.Interpolate;


        // Ignore Player / Enemy / PlayerAttack
        IgnoreGameplayCollisions(
            debrisCollider
        );


        // Velocity
        float speed =
            UnityEngine.Random.Range(
                minimumLaunchSpeed,
                maximumLaunchSpeed
            );

        body.linearVelocity =
            direction.normalized *
            speed;


        body.angularVelocity =
            UnityEngine.Random.Range(
                minimumAngularVelocity,
                maximumAngularVelocity
            );


        // Lifetime
        DestructibleDebris debris =
            particle.AddComponent<DestructibleDebris>();

        debris.Initialize(
            renderer,
            physicsMaterial,
            particleLifetime,
            fadeParticles,
            particleFadeStart
        );
    }


    // =====================================================
    // IGNORE PLAYER / ENEMIES / PLAYER ATTACK
    // =====================================================

    private void IgnoreGameplayCollisions(
        Collider2D debrisCollider
    )
    {
        Collider2D[] colliders =
            FindObjectsByType<Collider2D>(
                FindObjectsSortMode.None
            );

        foreach (Collider2D other in colliders)
        {
            if (
                other == null ||
                other == debrisCollider
            )
                continue;

            bool isPlayer =
                other.GetComponentInParent<Player>() != null;

            bool isAttack =
                other.GetComponentInParent<PlayerAttackHitbox>() != null;

            bool hasEnemyHealth =
                other.GetComponentInParent<EnemyHealth>() != null;

            if (
                isPlayer ||
                isAttack ||
                hasEnemyHealth
            )
            {
                Physics2D.IgnoreCollision(
                    debrisCollider,
                    other,
                    true
                );
            }
        }
    }


    // =====================================================
    // DESTRUCTION
    // =====================================================

    private void SpawnCoins()
    {
        if (!dropCoin) return;
        SpawnCoins(coinAmount);
    }

    private void SpawnCoins(int amount, bool onHit = false)
    {
        if (coinPrefab == null) return;
        if (maximumCoinsPerObject > 0)
            amount = Mathf.Min(amount, Mathf.Max(0, maximumCoinsPerObject - spawnedCoinCount));
        Vector3 position = transform.position + (onHit ? (Vector3)hitCoinSpawnOffset : Vector3.up * spawnOffsetY);
        for (int i = 0; i < amount; i++)
        {
            HitCoinTrajectory selected = onHit ? NextHitCoinTrajectory() : null;
            Vector3 actualPosition = selected != null ? transform.position + (Vector3)selected.spawnOffset : position;
            CoinPickup coin = Instantiate(coinPrefab, actualPosition, Quaternion.identity);
            spawnedCoinCount++;
            if (selected != null)
                coin.FollowPath(selected.controlA, selected.controlB, selected.end, selected.pathDuration,
                    selected.descentSpeed, selected.maxDescent, coinSceneryLayers, transform,
                    selected.continueUntilGround, selected.continuationSpeed, selected.maxContinuationDistance);
            else if (onHit)
                coin.FollowPath(hitCoinControlA, hitCoinControlB, hitCoinEnd, hitCoinPathDuration,
                    hitCoinDescentSpeed, hitCoinMaxDescent, coinSceneryLayers, transform,
                    hitCoinContinueUntilGround, hitCoinContinuationSpeed, hitCoinMaxContinuationDistance);
            else
                coin.FollowPath(coinControlA, coinControlB, coinEnd, coinPathDuration,
                    coinDescentSpeed, coinMaxDescent, coinSceneryLayers, transform,
                    coinContinueUntilGround, coinContinuationSpeed, coinMaxContinuationDistance);
        }
    }

    private void PlayDestructionEffects()
    {
        if (deathEffectsPlayed)
            return;

        deathEffectsPlayed = true;

        SpawnCoins();

        SpawnParticles(
            destructionParticleCount
        );

        if (destructionAnimationPrefab == null)
            return;

        Vector3 position =
            destructionAnimationSpawnPoint != null
                ? destructionAnimationSpawnPoint.position
                : transform.position;

        Quaternion rotation =
            destructionAnimationSpawnPoint != null
                ? destructionAnimationSpawnPoint.rotation
                : transform.rotation;

        GameObject animationObject =
            Instantiate(
                destructionAnimationPrefab,
                position,
                rotation
            );

        if (destructionAnimationLifetime > 0f)
        {
            Destroy(
                animationObject,
                destructionAnimationLifetime
            );
        }
    }


    // =====================================================
    // TRAJECTORY PREVIEW
    // =====================================================

    private bool HasCustomHitTrajectories()
    {
        if (hitCoinTrajectories == null) return false;
        foreach (HitCoinTrajectory path in hitCoinTrajectories)
            if (path != null) return true;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (showCoinTrajectory && dropCoin)
        {
            Vector3 start = transform.position + Vector3.up * spawnOffsetY;
            Vector3 previous = start;
            Gizmos.color = Color.yellow;
            for (int i = 1; i <= 40; i++)
            {
                Vector2 offset = CoinPickup.EvaluatePath(Vector2.zero, coinControlA, coinControlB, coinEnd, i / 40f);
                Vector3 next = start + (Vector3)offset;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
            Gizmos.DrawWireSphere(previous, 0.06f);
        }

        if (showHitCoinTrajectory && dropCoinsOnHit && HasCustomHitTrajectories())
        {
            Gizmos.color = Color.cyan;
            foreach (HitCoinTrajectory path in hitCoinTrajectories)
            {
                if (path == null) continue;
                Vector3 start = transform.position + (Vector3)path.spawnOffset;
                Vector3 previous = start;
                for (int i = 1; i <= 40; i++)
                {
                    Vector3 next = start + (Vector3)CoinPickup.EvaluatePath(Vector2.zero, path.controlA, path.controlB, path.end, i / 40f);
                    Gizmos.DrawLine(previous, next);
                    previous = next;
                }
                Gizmos.DrawWireSphere(previous, 0.06f);
            }
        }
        else if (showHitCoinTrajectory && dropCoinsOnHit)
        {
            Vector3 start = transform.position + (Vector3)hitCoinSpawnOffset;
            Vector3 previous = start;
            Gizmos.color = Color.cyan;
            for (int i = 1; i <= 40; i++)
            {
                Vector2 offset = CoinPickup.EvaluatePath(Vector2.zero, hitCoinControlA, hitCoinControlB, hitCoinEnd, i / 40f);
                Vector3 next = start + (Vector3)offset;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
            Gizmos.DrawWireSphere(previous, 0.06f);
        }

        if (!showTrajectoryPreview)
            return;

        if (
            particleSpawnPoints == null ||
            particleSpawnPoints.Length == 0
        )
        {
            DrawTrajectoryPreviewFromPoint(
                transform.position,
                null
            );

            return;
        }

        foreach (Transform spawnPoint in particleSpawnPoints)
        {
            if (spawnPoint == null)
                continue;

            DrawTrajectoryPreviewFromPoint(
                spawnPoint.position,
                spawnPoint
            );
        }
    }


    private void DrawTrajectoryPreviewFromPoint(
        Vector3 startPosition,
        Transform spawnPoint
    )
    {
        int lineCount =
            Mathf.Max(
                1,
                trajectoryPreviewLines
            );

        Vector2 baseDirection =
            GetPreviewBaseDirection(
                spawnPoint
            );

        for (int i = 0; i < lineCount; i++)
        {
            float normalized =
                lineCount == 1
                    ? 0.5f
                    : (float)i / (lineCount - 1);

            float angle =
                Mathf.Lerp(
                    -launchSpreadAngle * 0.5f,
                    launchSpreadAngle * 0.5f,
                    normalized
                );

            Vector2 direction =
                Quaternion.Euler(
                    0f,
                    0f,
                    angle
                ) *
                baseDirection;


            // Minimum speed
            if (showMinimumSpeedTrajectory)
            {
                Gizmos.color =
                    new Color(
                        1f,
                        0.75f,
                        0.2f,
                        0.65f
                    );

                DrawSingleTrajectory(
                    startPosition,
                    direction,
                    minimumLaunchSpeed
                );
            }


            // Maximum speed
            if (showMaximumSpeedTrajectory)
            {
                Gizmos.color =
                    new Color(
                        0.2f,
                        0.9f,
                        1f,
                        0.9f
                    );

                DrawSingleTrajectory(
                    startPosition,
                    direction,
                    maximumLaunchSpeed
                );
            }
        }


        // Point d'apparition
        Gizmos.color = Color.white;

        Gizmos.DrawWireSphere(
            startPosition,
            0.06f
        );


        // Direction centrale
        Gizmos.color = Color.green;

        Gizmos.DrawLine(
            startPosition,
            startPosition +
            (Vector3)baseDirection * 0.5f
        );
    }


    private Vector2 GetPreviewBaseDirection(
        Transform spawnPoint
    )
    {
        Vector2 direction;

        if (
            useSpawnPointDirection &&
            spawnPoint != null
        )
        {
            direction =
                spawnPoint.up;
        }
        else
        {
            direction =
                defaultLaunchDirection;
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.up;

        return direction.normalized;
    }


    private void DrawSingleTrajectory(
        Vector3 startPosition,
        Vector2 direction,
        float launchSpeed
    )
    {
        int steps =
            Mathf.Max(
                2,
                trajectoryPreviewSteps
            );

        float duration =
            Mathf.Max(
                0.05f,
                trajectoryPreviewDuration
            );

        Vector2 gravity =
            Physics2D.gravity *
            particleGravityScale;

        Vector2 initialVelocity =
            direction.normalized *
            launchSpeed;

        Vector3 previousPosition =
            startPosition;

        for (int i = 1; i <= steps; i++)
        {
            float t =
                duration *
                i /
                steps;

            Vector2 position =
                (Vector2)startPosition +
                initialVelocity * t +
                0.5f *
                gravity *
                t *
                t;

            Vector3 currentPosition =
                new Vector3(
                    position.x,
                    position.y,
                    startPosition.z
                );

            Gizmos.DrawLine(
                previousPosition,
                currentPosition
            );

            previousPosition =
                currentPosition;
        }
    }


    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        shakeDuration =
            Mathf.Max(
                0f,
                shakeDuration
            );

        shakeFrequency =
            Mathf.Max(
                0f,
                shakeFrequency
            );

        hitParticleCount =
            Mathf.Max(
                0,
                hitParticleCount
            );

        destructionParticleCount =
            Mathf.Max(
                0,
                destructionParticleCount
            );

        minimumLaunchSpeed =
            Mathf.Max(
                0f,
                minimumLaunchSpeed
            );

        maximumLaunchSpeed =
            Mathf.Max(
                minimumLaunchSpeed,
                maximumLaunchSpeed
            );

        particleGravityScale =
            Mathf.Max(
                0f,
                particleGravityScale
            );

        particleMass =
            Mathf.Max(
                0.001f,
                particleMass
            );

        minimumParticleScale =
            Mathf.Max(
                0.01f,
                minimumParticleScale
            );

        maximumParticleScale =
            Mathf.Max(
                minimumParticleScale,
                maximumParticleScale
            );

        particleLifetime =
            Mathf.Max(
                0.05f,
                particleLifetime
            );

        destructionAnimationLifetime =
            Mathf.Max(
                0f,
                destructionAnimationLifetime
            );

        trajectoryPreviewDuration =
            Mathf.Max(
                0.05f,
                trajectoryPreviewDuration
            );

        trajectoryPreviewSteps =
            Mathf.Max(
                2,
                trajectoryPreviewSteps
            );

        trajectoryPreviewLines =
            Mathf.Max(
                1,
                trajectoryPreviewLines
            );
    }
}


// =========================================================
// DEBRIS LIFETIME
// =========================================================

public class DestructibleDebris : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private PhysicsMaterial2D physicsMaterial;

    private float lifetime;
    private float age;

    private bool fade;
    private float fadeStart;

    private Color originalColor;


    public void Initialize(
        SpriteRenderer renderer,
        PhysicsMaterial2D material,
        float duration,
        bool fadeParticles,
        float fadeStartNormalized
    )
    {
        spriteRenderer =
            renderer;

        physicsMaterial =
            material;

        lifetime =
            Mathf.Max(
                0.05f,
                duration
            );

        fade =
            fadeParticles;

        fadeStart =
            Mathf.Clamp01(
                fadeStartNormalized
            );

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }


    private void Update()
    {
        age += Time.deltaTime;

        float progress =
            Mathf.Clamp01(
                age / lifetime
            );

        if (
            fade &&
            spriteRenderer != null &&
            progress >= fadeStart
        )
        {
            float fadeProgress =
                Mathf.InverseLerp(
                    fadeStart,
                    1f,
                    progress
                );

            Color color =
                originalColor;

            color.a =
                1f - fadeProgress;

            spriteRenderer.color =
                color;
        }

        if (progress >= 1f)
            Destroy(gameObject);
    }


    private void OnDestroy()
    {
        if (physicsMaterial != null)
            Destroy(physicsMaterial);
    }
}