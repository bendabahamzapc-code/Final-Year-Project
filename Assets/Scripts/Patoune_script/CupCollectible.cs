using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class CupCollectible : MonoBehaviour
{
    [Header("Cup Identity")]
    [SerializeField, Range(1, CupLevelTracker.CupCount)] private int cupNumber = 1;
    [Tooltip("Optional on prefab. Automatically finds the tracker in the level if empty.")]
    [SerializeField] private CupLevelTracker levelTracker;
    [Tooltip("Only enable if the player's pickup collider is a trigger.")]
    [SerializeField] private bool acceptPlayerTriggerColliders = false;

    [Header("Levitation")]
    [Tooltip("Maximum distance above and below the original position, in world units.")]
    [SerializeField, Min(0f)] private float levitationAmplitude = 0.2f;
    [Tooltip("Complete up/down cycles per second.")]
    [SerializeField, Min(0f)] private float levitationFrequency = 1f;
    [SerializeField] private float phaseOffsetDegrees = 0f;

    [Header("Pickup Sound")]
    [SerializeField] private AudioClip pickupSound;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 1f;

    [Header("Pickup Animation")]
    [SerializeField] private GameObject pickupEffectPrefab;
    [Tooltip("Optional. Uses the cup's current position if empty.")]
    [SerializeField] private Transform effectSpawnPoint;
    [Tooltip("Seconds before destroying the effect. 0 = the effect handles its own destruction.")]
    [SerializeField, Min(0f)] private float effectLifetime = 0.6f;

    private Rigidbody2D rb;
    private Vector2 initialPosition;
    private float elapsed;
    private bool collected;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        GetComponent<CircleCollider2D>().isTrigger = true;
        initialPosition = rb.position;
    }

    private void Start()
    {
        if (levelTracker == null)
            levelTracker = FindFirstObjectByType<CupLevelTracker>();

        if (levelTracker == null)
        {
            Debug.LogError("CupCollectible: no active CupLevelTracker in this level.", this);
            enabled = false;
            return;
        }

        // Handles a cup recreated after collection in the same scene.
        if (levelTracker.IsCollected(cupNumber))
            RemoveCup();
    }

    private void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        float phase = phaseOffsetDegrees * Mathf.Deg2Rad;
        float offset = Mathf.Sin(elapsed * levitationFrequency * 2f * Mathf.PI + phase)
                       * levitationAmplitude;
        rb.MovePosition(initialPosition + Vector2.up * offset);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || collected || levelTracker == null) return;
        if (other.isTrigger && !acceptPlayerTriggerColliders) return;
        if (other.GetComponentInParent<Player>() == null) return;

        // The tracker rejects duplicate numbers, including simultaneous contacts.
        collected = true;
        if (!levelTracker.TryCollect(cupNumber))
        {
            RemoveCup();
            return;
        }

        // Register the cup in the active save slot without changing level collection.
        SaveSlotManager.RegisterTrophy(cupNumber);

        levelTracker.PlayPickupSound(pickupSound, pickupVolume);

        if (pickupEffectPrefab != null)
        {
            Vector3 position = effectSpawnPoint != null
                ? effectSpawnPoint.position : transform.position;
            Quaternion rotation = effectSpawnPoint != null
                ? effectSpawnPoint.rotation : Quaternion.identity;
            GameObject effect = Instantiate(pickupEffectPrefab, position, rotation);
            if (effectLifetime > 0f) Destroy(effect, effectLifetime);
        }

        RemoveCup();
    }

    private void RemoveCup()
    {
        collected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnValidate()
    {
        cupNumber = Mathf.Clamp(cupNumber, 1, CupLevelTracker.CupCount);
        levitationAmplitude = Mathf.Max(0f, levitationAmplitude);
        levitationFrequency = Mathf.Max(0f, levitationFrequency);
        effectLifetime = Mathf.Max(0f, effectLifetime);
    }
}
