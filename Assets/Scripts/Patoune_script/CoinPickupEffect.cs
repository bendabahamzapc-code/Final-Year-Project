using UnityEngine;

[DisallowMultipleComponent]
public class CoinPickupEffect : MonoBehaviour
{
    [Header("Coin Pickup Effect")]
    [SerializeField] private GameObject effectPrefab;
    [SerializeField] private Vector2 effectOffset = Vector2.zero;
    [SerializeField, Min(0.01f)] private float effectLifetime = 0.5f;
    [SerializeField] private bool followPlayer = true;

    public void PlayEffect()
    {
        if (!isActiveAndEnabled || effectPrefab == null) return;

        Vector3 position = transform.position + (Vector3)effectOffset;
        // Each pickup creates its own animation instance.
        GameObject effect = Instantiate(effectPrefab, position, Quaternion.identity,
            followPlayer ? transform : null);
        Destroy(effect, Mathf.Max(0.01f, effectLifetime));
    }
}
