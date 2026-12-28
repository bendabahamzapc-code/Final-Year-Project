using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyDeathController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;

    [Tooltip("Mets ici uniquement le GameObject visuel contenant le SpriteRenderer.")]
    [SerializeField] private Transform visualTransform;

    [Header("Death Launch")]
    [SerializeField] private float horizontalLaunchForce = 6f;
    [SerializeField] private float verticalLaunchForce = 5f;

    [Header("Death Physics")]
    [SerializeField] private float deathGravityScale = 3f;

    [Tooltip("Utile notamment pour les ennemis volants.")]
    [SerializeField] private bool forceDynamicBodyOnDeath = true;

    [Header("Death Rotation")]
    [SerializeField] private float deathRotationZ = 90f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Death Effect")]
    [SerializeField] private GameObject deathEffectPrefab;
    [SerializeField] private Transform deathEffectSpawnPoint;

    [Tooltip("Durée avant la suppression du prefab de mort. 0 = aucune suppression automatique.")]
    [SerializeField] private float deathEffectLifetime = 0.5f;

    [Header("Death Safety")]
    [Tooltip("Duree maximale avant la disparition forcee de l'ennemi.")]
    [SerializeField, Min(0.1f)] private float maxDeathDuration = 5f;

    [Header("Disable Behaviours On Death")]
    [Tooltip("IA, patrouille, mouvement, vol, etc.")]
    [SerializeField] private MonoBehaviour[] behavioursToDisable;

    private EnemyDamage enemyDamage;

    private bool deathStarted;
    private bool touchedGround;

    private float deathTimer;

    public bool DeathStarted => deathStarted;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        enemyDamage = GetComponent<EnemyDamage>();

        if (visualTransform == null)
            visualTransform = transform;
    }

    private void Update()
    {
        // Securite independante des collisions
        // et des etats comportementaux de l'ennemi.

        if (!deathStarted || touchedGround)
            return;

        deathTimer += Time.deltaTime;

        if (deathTimer >= maxDeathDuration)
        {
            LandOnGround();
        }
    }

    public void StartDeath(Vector2 damageSourcePosition)
    {
        if (deathStarted)
            return;

        deathStarted = true;
        touchedGround = false;

        deathTimer = 0f;

        // Derniere securite si un autre composant
        // desactive accidentellement ce script.
        Destroy(gameObject, maxDeathDuration + 0.25f);

        // DISABLE DAMAGE

        if (enemyDamage != null)
            enemyDamage.enabled = false;

        // DISABLE AI / MOVEMENT

        if (behavioursToDisable != null)
        {
            foreach (MonoBehaviour behaviour in behavioursToDisable)
            {
                if (behaviour == null)
                    continue;

                if (behaviour == this)
                    continue;

                if (behaviour == enemyDamage)
                    continue;

                behaviour.enabled = false;
            }
        }

        // DEATH PHYSICS

        if (rb != null)
        {
            if (forceDynamicBodyOnDeath)
                rb.bodyType = RigidbodyType2D.Dynamic;

            rb.gravityScale = deathGravityScale;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            // Evite que le Rigidbody reste endormi
            // au moment de la mort.
            rb.WakeUp();
        }

        // ROTATE VISUAL

        if (visualTransform != null)
        {
            Vector3 rotation = visualTransform.localEulerAngles;
            rotation.z = deathRotationZ;
            visualTransform.localEulerAngles = rotation;
        }

        // LAUNCH

        if (rb == null)
            return;

        float launchDirection =
            transform.position.x >= damageSourcePosition.x
                ? 1f
                : -1f;

        Vector2 deathForce = new Vector2(
            launchDirection * horizontalLaunchForce,
            verticalLaunchForce
        );

        rb.AddForce(deathForce, ForceMode2D.Impulse);
    }

    // GROUND COLLISION

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckDeathGroundCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Detecte egalement un contact avec le sol
        // qui existait deja avant la mort.

        if (!deathStarted || touchedGround)
            return;

        // Ne supprime pas l'ennemi pendant
        // la montee de son saut de mort.

        if (rb != null && rb.linearVelocity.y > 0.05f)
            return;

        CheckDeathGroundCollision(collision);
    }

    private void CheckDeathGroundCollision(Collision2D collision)
    {
        if (!deathStarted)
            return;

        if (touchedGround)
            return;

        int collisionLayer = 1 << collision.gameObject.layer;

        if ((groundLayer.value & collisionLayer) == 0)
            return;

        LandOnGround();
    }

    // FINAL DEATH

    private void LandOnGround()
    {
        if (touchedGround)
            return;

        touchedGround = true;

        if (deathEffectPrefab != null)
        {
            Vector3 spawnPosition =
                deathEffectSpawnPoint != null
                    ? deathEffectSpawnPoint.position
                    : transform.position;

            GameObject deathEffect = Instantiate(
                deathEffectPrefab,
                spawnPosition,
                Quaternion.identity
            );

            // Suppression automatique de l'animation

            if (deathEffectLifetime > 0f)
            {
                Destroy(deathEffect, deathEffectLifetime);
            }
        }

        Destroy(gameObject);
    }

    // VALIDATION

    private void OnValidate()
    {
        horizontalLaunchForce = Mathf.Max(0f, horizontalLaunchForce);
        verticalLaunchForce = Mathf.Max(0f, verticalLaunchForce);
        deathGravityScale = Mathf.Max(0f, deathGravityScale);
        deathEffectLifetime = Mathf.Max(0f, deathEffectLifetime);

        maxDeathDuration = Mathf.Max(0.1f, maxDeathDuration);
    }
}