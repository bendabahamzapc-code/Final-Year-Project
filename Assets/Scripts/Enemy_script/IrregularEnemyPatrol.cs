
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class IrregularEnemyPatrol : MonoBehaviour
{
    public enum PatrolAxis
    {
        Horizontal,
        Vertical
    }

    public enum StartingDirection
    {
        Positive,
        Negative
    }

    [Header("Main Patrol")]
    [SerializeField] private PatrolAxis patrolAxis =
        PatrolAxis.Horizontal;

    [SerializeField] private StartingDirection startingDirection =
        StartingDirection.Positive;

    [SerializeField, Min(0f)] private float moveSpeed = 2f;

    [Header("Patrol Wall")]
    [SerializeField] private string patrolWallTag = "mur patrouille";

    [Header("Irregular Movement")]
    [SerializeField] private float irregularityIntensity = 0.5f;
    [SerializeField] private float irregularitySpeed = 1.5f;

    [Header("Visual")]
    [SerializeField] private bool flipSpriteWhenHorizontal = true;
    [SerializeField] private Transform visualTransform;

    [Header("Gizmos")]
    [SerializeField] private bool drawPatrolPath = true;

    private Rigidbody2D rb;
    private EnemyDeathController deathController;

    private Vector2 startPosition;
    private int currentDirection = 1;
    private float noiseSeed;

    private readonly HashSet<Collider2D> turnedWalls =
        new HashSet<Collider2D>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        deathController = GetComponent<EnemyDeathController>();

        if (visualTransform == null)
        {
            visualTransform = transform;
        }

        currentDirection =
            startingDirection == StartingDirection.Positive
                ? 1
                : -1;
    }

    private void Start()
    {
        startPosition = rb.position;

        noiseSeed = Random.Range(0f, 1000f);

        UpdateVisualDirection();
    }

    private void FixedUpdate()
    {
        if (IsDead())
            return;

        MoveEnemy();
    }

  // =====MOVEMENT=====

    private void MoveEnemy()
    {
        Vector2 mainAxis;
        Vector2 secondaryAxis;

        if (patrolAxis == PatrolAxis.Horizontal)
        {
            mainAxis = Vector2.right;
            secondaryAxis = Vector2.up;
        }
        else
        {
            mainAxis = Vector2.up;
            secondaryAxis = Vector2.right;
        }

        float mainMovement =
            currentDirection *
            moveSpeed *
            Time.fixedDeltaTime;

        // Preserve the original irregular movement.
        float noiseValue = Mathf.PerlinNoise(
            noiseSeed,
            Time.time * irregularitySpeed
        );

        float secondaryOffset =
            (noiseValue * 2f - 1f) *
            irregularityIntensity;

        float currentSecondaryOffset =
            Vector2.Dot(
                rb.position - startPosition,
                secondaryAxis
            );

        Vector2 targetPosition =
            rb.position
            + mainAxis * mainMovement
            + secondaryAxis *
            (secondaryOffset - currentSecondaryOffset);

        rb.MovePosition(targetPosition);
    }

  // =====PATROL WALL=====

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

        // Prevent multiple turns against the same wall.
        if (turnedWalls.Contains(wallCollider))
            return;

        float wallPosition;
        float enemyPosition;

        if (patrolAxis == PatrolAxis.Horizontal)
        {
            wallPosition = wallCollider.bounds.center.x;
            enemyPosition = rb.position.x;
        }
        else
        {
            wallPosition = wallCollider.bounds.center.y;
            enemyPosition = rb.position.y;
        }

        float wallOffset = wallPosition - enemyPosition;

        // Ignore walls located behind the enemy.
        if (wallOffset * currentDirection < -0.01f)
            return;

        turnedWalls.Add(wallCollider);

        ChangeDirection(-currentDirection);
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
        turnedWalls.Remove(collision.collider);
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
        turnedWalls.Remove(collision);
    }

  // =====DIRECTION=====

    private void ChangeDirection(int newDirection)
    {
        if (currentDirection == newDirection)
            return;

        currentDirection = newDirection;

        UpdateVisualDirection();
    }

  // =====VISUAL=====

    private void UpdateVisualDirection()
    {
        if (!flipSpriteWhenHorizontal)
            return;

        if (patrolAxis != PatrolAxis.Horizontal)
            return;

        if (visualTransform == null)
            return;

        Vector3 scale = visualTransform.localScale;

        scale.x = Mathf.Abs(scale.x) * currentDirection;

        visualTransform.localScale = scale;
    }

  // =====MORT=====

    private bool IsDead()
    {
        return deathController != null &&
               deathController.DeathStarted;
    }

  // =====VALIDATION=====

    private void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);

        irregularityIntensity =
            Mathf.Max(0f, irregularityIntensity);

        irregularitySpeed =
            Mathf.Max(0f, irregularitySpeed);
    }

  // =====PRÉVISUALISATION=====

    private void OnDrawGizmosSelected()
    {
        if (!drawPatrolPath)
            return;

        Vector3 mainAxis =
            patrolAxis == PatrolAxis.Horizontal
                ? Vector3.right
                : Vector3.up;

        Vector3 secondaryAxis =
            patrolAxis == PatrolAxis.Horizontal
                ? Vector3.up
                : Vector3.right;

        int gizmoDirection = Application.isPlaying
            ? currentDirection
            : startingDirection == StartingDirection.Positive
                ? 1
                : -1;

        Vector3 center = transform.position;

        Vector3 direction =
            mainAxis * gizmoDirection;

        Vector3 arrowEnd =
            center + direction;

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(center, arrowEnd);

        Gizmos.DrawLine(
            arrowEnd,
            arrowEnd - direction * 0.25f
            + secondaryAxis * 0.2f
        );

        Gizmos.DrawLine(
            arrowEnd,
            arrowEnd - direction * 0.25f
            - secondaryAxis * 0.2f
        );

        // montre la range
        Gizmos.color = Color.cyan;

        Vector3 rangeCenter = center;

        if (Application.isPlaying)
        {
            rangeCenter -= secondaryAxis *
                Vector3.Dot(
                    center - (Vector3)startPosition,
                    secondaryAxis
                );
        }

        Vector3 offset =
            secondaryAxis * irregularityIntensity;

        Gizmos.DrawLine(
            rangeCenter + offset - mainAxis,
            rangeCenter + offset + mainAxis
        );

        Gizmos.DrawLine(
            rangeCenter - offset - mainAxis,
            rangeCenter - offset + mainAxis
        );
    }
}
