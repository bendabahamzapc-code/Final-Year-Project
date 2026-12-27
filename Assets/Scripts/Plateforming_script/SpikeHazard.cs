
using UnityEngine;

public class SpikeHazard : MonoBehaviour
{
    [SerializeField, Min(1)] private int damageAmount = 1;

    private void OnCollisionEnter2D(Collision2D collision)
        => Hit(collision.collider);

    private void OnTriggerEnter2D(Collider2D collision)
        => Hit(collision);

    private void Hit(Collider2D target)
    {
        // Ignore les hitboxes d'attaque et les autres triggers.
        if (target == null || target.isTrigger) return;

        var health = target.GetComponentInParent<PlayerHealth>();

        if (health == null || health.IsDead) return;

        // Verifie que le collider appartient au corps du joueur.
        Rigidbody2D playerRb = health.GetComponent<Rigidbody2D>();

        if (playerRb == null ||
            target.attachedRigidbody != playerRb) return;

        var respawn = health.GetComponent<PlayerHazardRespawn>();

        if (respawn != null && respawn.IsRespawning) return;

        int before = health.CurrentHealth;

        health.TakeHazardDamage(damageAmount, transform.position);

        if (!health.IsDead && health.CurrentHealth < before && respawn != null)
            respawn.BeginRespawn();
    }
}
