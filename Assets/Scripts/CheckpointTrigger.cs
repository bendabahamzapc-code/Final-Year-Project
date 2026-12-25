using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class CheckpointTrigger : MonoBehaviour
{
    [Header("Checkpoint")]
    [Tooltip("Optional. If empty, the checkpoint object's position is used.")]
    [SerializeField] private Transform respawnPoint;

    [Tooltip("Only enable if the player's pickup collider is a trigger.")]
    [SerializeField] private bool acceptPlayerTriggerColliders = false;

    [Tooltip("Camera target for the room where the player respawns. Leave empty to keep the default camera behavior.")]
    [SerializeField] private Transform cameraPoint;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || other == null) return;
        if (other.isTrigger && !acceptPlayerTriggerColliders) return;

        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;

        PlayerCheckpointRespawn checkpoint = player.GetComponent<PlayerCheckpointRespawn>();
        if (checkpoint == null || !checkpoint.isActiveAndEnabled) return;

        Vector2 position = respawnPoint != null
            ? (Vector2)respawnPoint.position
            : (Vector2)transform.position;

        if (cameraPoint != null)
        {
            checkpoint.ActivateCheckpoint(position, (Vector2)cameraPoint.position);
            return;
        }

        checkpoint.ActivateCheckpoint(position);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 point = respawnPoint != null ? respawnPoint.position : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(point, 0.2f);
        Gizmos.DrawLine(transform.position, point);
    }
}
