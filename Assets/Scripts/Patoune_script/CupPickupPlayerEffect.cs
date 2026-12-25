using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Player))]
public class CupPickupPlayerEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CupLevelTracker levelTracker;
    [SerializeField] private GameObject effectPrefab;
    [Tooltip("Optional. Uses the Player transform if empty.")]
    [SerializeField] private Transform effectAnchor;

    [Header("Effect Settings")]
    [SerializeField] private Vector2 effectOffset = Vector2.zero;
    [SerializeField, Min(0.01f)] private float effectLifetime = 0.6f;

    private CupLevelTracker subscribedTracker;

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        // Retry once if the level tracker was not ready in OnEnable.
        Subscribe();
        if (subscribedTracker == null)
            Debug.LogWarning("CupPickupPlayerEffect: no active CupLevelTracker found.", this);
    }

    private void Subscribe()
    {
        if (subscribedTracker != null) return;

        if (levelTracker == null)
            levelTracker = FindFirstObjectByType<CupLevelTracker>();

        if (levelTracker == null) return;

        subscribedTracker = levelTracker;
        subscribedTracker.CupCollected += OnCupCollected;
    }

    private void OnDisable()
    {
        if (subscribedTracker != null)
            subscribedTracker.CupCollected -= OnCupCollected;
        subscribedTracker = null;
    }

    private void OnCupCollected(int cupNumber)
    {
        if (!isActiveAndEnabled || effectPrefab == null) return;

        Transform parent = effectAnchor != null ? effectAnchor : transform;
        // Each valid collection spawns an independent effect that follows the player.
        GameObject effect = Instantiate(effectPrefab, parent, false);
        effect.transform.localPosition = (Vector3)effectOffset;
        Destroy(effect, Mathf.Max(0.01f, effectLifetime));
    }
}
