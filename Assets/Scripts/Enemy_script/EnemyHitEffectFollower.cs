using UnityEngine;

// Optional world-space following, without parenting to the enemy.
public class EnemyHitEffectFollower : MonoBehaviour
{
    private Transform target;
    private Vector3 offset;

    public void Initialize(Transform enemy, Vector3 worldOffset)
    {
        target = enemy;
        offset = worldOffset;
    }

    private void LateUpdate()
    {
        if (target != null && target.gameObject.activeInHierarchy)
            transform.position = target.position + offset;
    }
}
