using UnityEngine;

[DisallowMultipleComponent]
public class DemoEnemyDamage : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField, Min(0)]
    private int damageAmount = 1;

    [Header("References")]
    [SerializeField]
    private EnemyDeathController deathController;

    private void Awake()
    {
        if (deathController == null)
        {
            deathController =
                GetComponentInParent<EnemyDeathController>();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryDamagePlayer(collision);
    }

    private void TryDamagePlayer(Collider2D target)
    {
        if (!isActiveAndEnabled ||
            target == null ||
            target.isTrigger ||
            damageAmount <= 0)
        {
            return;
        }

        if (deathController != null &&
            deathController.DeathStarted)
        {
            return;
        }

        PlayerHealth playerHealth =
            target.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null ||
            playerHealth.IsDead)
        {
            return;
        }

        Rigidbody2D playerBody =
            playerHealth.GetComponent<Rigidbody2D>();

        if (playerBody == null ||
            target.attachedRigidbody != playerBody)
        {
            return;
        }

        DemoImmortalHeart.ApplyDamage(
            playerHealth,
            damageAmount,
            transform.position,
            false
        );
    }
}