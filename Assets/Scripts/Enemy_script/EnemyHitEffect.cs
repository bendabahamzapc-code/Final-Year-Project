using UnityEngine;

[DisallowMultipleComponent]
public class EnemyHitEffect : MonoBehaviour
{
    [SerializeField] private bool enableHitEffect = true;
    [SerializeField] private GameObject effectPrefab;
    [SerializeField, Min(0f)] private float horizontalOffset = 0.3f;
    [SerializeField] private float verticalOffset = 0f;
    [SerializeField, Min(0.01f)] private float effectLifetime = 0.5f;
    [SerializeField] private bool originalAnimationFacesRight = true;
    [SerializeField] private bool followEnemy = false;

    public void PlayHitEffect(Vector2 damageSourcePosition)
    {
        if (!isActiveAndEnabled || !enableHitEffect || effectPrefab == null)
            return;

        float direction = damageSourcePosition.x <= transform.position.x ? 1f : -1f;
        Vector3 offset = new Vector3(direction * horizontalOffset, verticalOffset, 0f);
        // Independent root: the effect survives enemy destruction.
        GameObject root = new GameObject("Enemy Hit Effect Instance");
        root.transform.position = transform.position + offset;
        float mirror = direction * (originalAnimationFacesRight ? 1f : -1f);
        root.transform.localScale = new Vector3(mirror, 1f, 1f);
        GameObject effect = Instantiate(effectPrefab, root.transform, false);
        effect.transform.localPosition = Vector3.zero;
        if (followEnemy)
            root.AddComponent<EnemyHitEffectFollower>().Initialize(transform, offset);
        Destroy(root, Mathf.Max(0.01f, effectLifetime));
    }
}
