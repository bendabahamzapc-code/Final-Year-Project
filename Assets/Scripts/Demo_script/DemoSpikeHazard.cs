using UnityEngine;

[DisallowMultipleComponent]
public class DemoSpikeHazard : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField, Min(1)]
    private int damageAmount = 1;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Hit(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Hit(collision);
    }

    private void Hit(Collider2D target)
    {
        if (!isActiveAndEnabled ||
            target == null ||
            target.isTrigger)
        {
            return;
        }

        PlayerHealth health =
            target.GetComponentInParent<PlayerHealth>();

        if (health == null || health.IsDead)
            return;

        Rigidbody2D playerRb =
            health.GetComponent<Rigidbody2D>();

        // Ignore les hitboxes d'attaque et
        // les colliders qui ne font pas partie du joueur.
        if (playerRb == null ||
            target.attachedRigidbody != playerRb)
        {
            return;
        }

        PlayerHazardRespawn respawn =
            health.GetComponent<PlayerHazardRespawn>();

        if (respawn != null &&
            respawn.IsRespawning)
        {
            return;
        }

        bool damageAccepted =
            DemoImmortalHeart.ApplyDamage(
                health,
                damageAmount,
                transform.position,
                true
            );

        // Le respawn reste obligatoire,
        // meme si les PV ont ete restaures.
        if (damageAccepted &&
            !health.IsDead &&
            respawn != null)
        {
            respawn.BeginRespawn();
        }
    }
}