
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class CheckpointTrigger : MonoBehaviour
{
    [Header("Checkpoint")]
    [Tooltip("Optional. If empty, the checkpoint object's position is used.")]
    [SerializeField] private Transform respawnPoint;

    [Tooltip("Only enable if the player's pickup collider is a trigger.")]
    [SerializeField] private bool acceptPlayerTriggerColliders = false;

    [Tooltip("Camera target for the room where the player respawns. Leave empty to keep the default camera behavior.")]
    [SerializeField] private Transform cameraPoint;

    [Header("Checkpoint Healing")]
    [Tooltip("Fully restores the player's health on the first activation only.")]
    [SerializeField] private bool healOnFirstActivation = true;

    [Header("Checkpoint Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;

    [Header("Activation Animation")]
    [SerializeField] private GameObject activationEffectPrefab;
    [SerializeField] private Transform activationEffectPoint;
    [SerializeField, Min(0.01f)] private float activationEffectLifetime = 1f;

    [Header("Activation SFX")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip activationSound;
    [SerializeField, Range(0f, 1f)] private float activationVolume = 1f;

    private bool isVisualActive;
    private Sprite originalSprite;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (spriteRenderer != null)
            originalSprite = spriteRenderer.sprite;
    }

    private void Start()
    {
        SetCheckpointVisual(
            PlayerCheckpointRespawn.IsCurrentCheckpoint(
                gameObject.scene,
                GetRespawnPosition()
            )
        );
    }

    private void LateUpdate()
    {
        bool shouldBeActive =
            PlayerCheckpointRespawn.IsCurrentCheckpoint(
                gameObject.scene,
                GetRespawnPosition()
            );

        if (isVisualActive != shouldBeActive)
            SetCheckpointVisual(shouldBeActive);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || other == null) return;
        if (other.isTrigger && !acceptPlayerTriggerColliders) return;

        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;

        PlayerCheckpointRespawn checkpoint = player.GetComponent<PlayerCheckpointRespawn>();
        if (checkpoint == null || !checkpoint.isActiveAndEnabled) return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        Vector2 position = GetRespawnPosition();

        bool wasAlreadyActive =
            PlayerCheckpointRespawn.IsCurrentCheckpoint(
                gameObject.scene,
                position
            );

        // Verifie si le checkpoint a deja ete active
        // avant de mettre a jour le checkpoint actuel.
        bool wasAlreadyActivated =
            PlayerCheckpointRespawn.HasActivatedCheckpoint(
                gameObject.scene,
                position
            );

        if (cameraPoint != null)
        {
            checkpoint.ActivateCheckpoint(position, (Vector2)cameraPoint.position);
        }
        else
        {
            checkpoint.ActivateCheckpoint(position);
        }

        SetCheckpointVisual(true);

        // Soin complet uniquement lors de la premiere activation.
        if (healOnFirstActivation &&
            !wasAlreadyActivated &&
            health != null)
        {
            health.HealToFull();
        }

        if (!wasAlreadyActive)
        {
            PlayActivationEffect();
            PlayActivationSound();
        }
    }

    private Vector2 GetRespawnPosition()
    {
        return respawnPoint != null
            ? (Vector2)respawnPoint.position
            : (Vector2)transform.position;
    }

    private void SetCheckpointVisual(bool active)
    {
        isVisualActive = active;

        if (spriteRenderer == null) return;

        if (active)
        {
            if (activeSprite != null)
                spriteRenderer.sprite = activeSprite;
        }
        else
        {
            spriteRenderer.sprite = inactiveSprite != null
                ? inactiveSprite
                : originalSprite;
        }
    }

    private void PlayActivationEffect()
    {
        if (activationEffectPrefab == null) return;

        Transform effectPoint = activationEffectPoint != null
            ? activationEffectPoint
            : transform;

        GameObject effect = Instantiate(
            activationEffectPrefab,
            effectPoint.position,
            effectPoint.rotation,
            effectPoint
        );

        Destroy(effect, Mathf.Max(0.01f, activationEffectLifetime));
    }

    private void PlayActivationSound()
    {
        if (audioSource == null || activationSound == null) return;

        audioSource.PlayOneShot(
            activationSound,
            activationVolume
        );
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 point = respawnPoint != null ? respawnPoint.position : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(point, 0.2f);
        Gizmos.DrawLine(transform.position, point);
    }
}
