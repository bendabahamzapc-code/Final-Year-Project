using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class DemoImmortalHeartPickup : MonoBehaviour
{
    [Header("Pickup Settings")]
    [SerializeField] private bool destroyAfterPickup = true;

    [Header("Pickup Effect")]
    [SerializeField] private GameObject pickupEffectPrefab;
    [SerializeField] private Transform effectSpawnPoint;

    [SerializeField, Min(0f)]
    private float effectLifetime = 1f;

    [Header("Events")]
    [SerializeField] private UnityEvent onHeartCollected;

    private bool collected;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    // =====================================================
    // PICKUP DETECTION
    // =====================================================

    private void TryCollect(Collider2D other)
    {
        if (!isActiveAndEnabled ||
            collected ||
            other == null ||
            other.isTrigger)
        {
            return;
        }

        if (ScenePixelTransition.InputLocked ||
            LevelStartGate.InputLocked ||
            Time.timeScale <= 0f)
        {
            return;
        }

        DemoImmortalHeart heart =
            other.GetComponentInParent<DemoImmortalHeart>();

        if (heart == null)
            return;

        Rigidbody2D playerBody =
            heart.GetComponent<Rigidbody2D>();

        // Ignore les hitboxes d'attaque.
        if (playerBody == null ||
            other.attachedRigidbody != playerBody)
        {
            return;
        }

        if (!heart.ActivateHeart())
            return;

        collected = true;

        PlayPickupEffect();

        onHeartCollected?.Invoke();

        if (destroyAfterPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // =====================================================
    // PICKUP EFFECT
    // =====================================================

    private void PlayPickupEffect()
    {
        if (pickupEffectPrefab == null)
            return;

        Transform spawnPoint =
            effectSpawnPoint != null
                ? effectSpawnPoint
                : transform;

        GameObject effect = Instantiate(
            pickupEffectPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        if (effectLifetime > 0f)
        {
            Destroy(effect, effectLifetime);
        }
    }
}