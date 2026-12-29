
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-500)]
public class RoomActivityController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Room Settings")]
    [SerializeField] private Vector2 roomSize =
        new Vector2(20f, 12f);

    [Header("Enemy Respawners")]
    [SerializeField] private EnemyRespawner[] enemyRespawners;

    [Header("Moving Platforms")]
    [SerializeField] private MovingPlatform[] movingPlatforms;

    private bool roomActive;

    public bool IsRoomActive => roomActive;

    private void Awake()
    {
        roomActive = false;

        SetRespawnersActive(false);
        SetPlatformsActive(false);
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError(
                "RoomActivityController: Player is missing.",
                this
            );

            enabled = false;
            return;
        }

        UpdateRoomActivity();
    }

    private void LateUpdate()
    {
        UpdateRoomActivity();
    }

    private void UpdateRoomActivity()
    {
        if (player == null)
            return;

        bool playerInside = IsPlayerInsideRoom();

        if (playerInside == roomActive)
            return;

        roomActive = playerInside;

        SetPlatformsActive(roomActive);
        SetRespawnersActive(roomActive);

        Physics2D.SyncTransforms();
    }

    private bool IsPlayerInsideRoom()
    {
        Vector3 localPosition =
            transform.InverseTransformPoint(
                player.position
            );

        return
            Mathf.Abs(localPosition.x) <= roomSize.x * 0.5f &&
            Mathf.Abs(localPosition.y) <= roomSize.y * 0.5f;
    }

    private void SetRespawnersActive(bool active)
    {
        if (enemyRespawners == null)
            return;

        foreach (EnemyRespawner respawner in enemyRespawners)
        {
            if (respawner != null)
            {
                respawner.SetRoomActive(active);
            }
        }
    }

    private void SetPlatformsActive(bool active)
    {
        if (movingPlatforms == null)
            return;

        foreach (MovingPlatform platform in movingPlatforms)
        {
            if (platform != null)
            {
                platform.SetRoomActive(active);
            }
        }
    }

    private void OnDisable()
    {
        roomActive = false;

        SetRespawnersActive(false);
        SetPlatformsActive(false);
    }

    private void OnValidate()
    {
        roomSize.x = Mathf.Max(0.1f, roomSize.x);
        roomSize.y = Mathf.Max(0.1f, roomSize.y);
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;

        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = roomActive
            ? Color.green
            : Color.yellow;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(
                roomSize.x,
                roomSize.y,
                0.1f
            )
        );

        Gizmos.matrix = previousMatrix;
    }
}
