
using UnityEngine;

public class SpikeHazard : MonoBehaviour
{
    [SerializeField, Min(1)] private int damageAmount = 1;

    private void OnCollisionEnter2D(Collision2D collision)
        => Hit(collision.gameObject);

    private void OnTriggerEnter2D(Collider2D collision)
        => Hit(collision.gameObject);

    private void Hit(GameObject target)
    {
        var health = target.GetComponentInParent<PlayerHealth>();

        if (health == null || health.IsDead) return;

        var respawn = health.GetComponent<PlayerHazardRespawn>();

        if (respawn != null && respawn.IsRespawning) return;

        int before = health.CurrentHealth;

        health.TakeHazardDamage(damageAmount, transform.position);

        if (!health.IsDead && health.CurrentHealth < before && respawn != null)
            respawn.BeginRespawn();
    }
}
