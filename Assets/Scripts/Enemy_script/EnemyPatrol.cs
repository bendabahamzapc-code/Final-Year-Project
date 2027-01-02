
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPatrol : MonoBehaviour
{
    public enum StartDirection
    {
        Left,
        Right
    }

    [Header("Patrol Settings")]
    [SerializeField, Min(0f)] private float moveSpeed = 2f;

    [SerializeField] private StartDirection startingDirection =
        StartDirection.Right;

    [Header("Patrol Wall")]
    [SerializeField] private string patrolWallTag = "mur patrouille";

    [Header("Visual")]
    [SerializeField] private bool flipSprite = true;

    private Rigidbody2D rb;
    private EnemyDeathController deathController;

    private int direction = 1;

    private Collider2D lastTurnWall;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        deathController = GetComponent<EnemyDeathController>();

        direction = startingDirection == StartDirection.Right
            ? 1
            : -1;
    }

    private void Start()
    {
        Flip();
    }

    private void FixedUpdate()
    {
        if (IsDead())
            return;

        Patrol();
    }

   // =====MOUVEMENT DE LA PATROUILLE=====
    private void Patrol()
    {
        Vector2 movement =
            Vector2.right *
            direction *
            moveSpeed *
            Time.fixedDeltaTime;

        rb.MovePosition(rb.position + movement);
    }

  // =====PATROLL=====

    private bool IsPatrolWall(GameObject touchedObject)
    {
        if (touchedObject == null)
            return false;

        Transform current = touchedObject.transform;

        while (current != null)
        {
            if (current.CompareTag(patrolWallTag))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void HandlePatrolWall(Collider2D wallCollider)
    {
        if (!isActiveAndEnabled || IsDead())
            return;

        if (wallCollider == null)
            return;

        if (!IsPatrolWall(wallCollider.gameObject))
            return;

        float wallX = wallCollider.bounds.center.x;
        float enemyX = rb.position.x;

        int newDirection = direction;

        // Wall on the right.
        if (wallX > enemyX + 0.01f)
        {
            newDirection = -1;
        }

        // Wall on the left.
        else if (wallX < enemyX - 0.01f)
        {
            newDirection = 1;
        }

        // Same center: avoid repeated direction changes.
        else if (lastTurnWall != wallCollider)
        {
            newDirection = -direction;
        }

        if (newDirection == direction)
            return;

        direction = newDirection;
        lastTurnWall = wallCollider;

        Flip();
    }

  // =====COLLISION=====

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandlePatrolWall(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandlePatrolWall(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (lastTurnWall == collision.collider)
            lastTurnWall = null;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandlePatrolWall(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandlePatrolWall(collision);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (lastTurnWall == collision)
            lastTurnWall = null;
    }

  // =====FLIP DU SPRITE=====

    private void Flip()
    {
        if (!flipSprite)
            return;

        Vector3 scale = transform.localScale;

        scale.x = Mathf.Abs(scale.x) * direction;

        transform.localScale = scale;
    }

  // =====MORT=====

    private bool IsDead()
    {
        return deathController != null &&
               deathController.DeathStarted;
    }

 //=====VISUEL DE LA FLECHE SUR UNITY=====

    private void OnDrawGizmosSelected()
    {
        int gizmoDirection = Application.isPlaying
            ? direction
            : startingDirection == StartDirection.Right
                ? 1
                : -1;

        Vector3 origin = transform.position;

        Vector3 end =
            origin + Vector3.right * gizmoDirection;

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(origin, end);

        Gizmos.DrawLine(
            end,
            end + new Vector3(
                -gizmoDirection * 0.25f, 0.2f, 0f)
        );

        Gizmos.DrawLine(
            end,
            end + new Vector3(
                -gizmoDirection * 0.25f, -0.2f, 0f)
        );
    }
}
