
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(Player), typeof(Rigidbody2D))]
[DefaultExecutionOrder(-1000)]
public class PlayerCheckpointRespawn : MonoBehaviour
{
    // Session-only checkpoint. Never written to PlayerPrefs or save slots.
    private static bool hasCheckpoint;
    private static string checkpointScene;
    private static Vector2 checkpointPosition;

    // Memorise tous les checkpoints actives pendant la session.
    private static readonly HashSet<Vector2> activatedCheckpoints =
        new HashSet<Vector2>();

    [Header("Checkpoint Camera")]
    [Tooltip("Optional. Automatically finds the active camera controller if empty.")]
    [SerializeField] private CameraScreenController cameraController;

    private static bool hasCheckpointCamera;
    private static Vector2 checkpointCameraPosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        ClearCheckpoint();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static string SceneKey(Scene scene)
    {
        return string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Reloading the same gameplay scene preserves the checkpoint.
        // Returning to the main menu (or loading another single scene) clears it.
        if (mode == LoadSceneMode.Single && hasCheckpoint &&
            SceneKey(scene) != checkpointScene)
        {
            ClearCheckpoint();
        }
    }

    public static void ClearCheckpoint()
    {
        hasCheckpoint = false;
        checkpointScene = null;
        hasCheckpointCamera = false;
        checkpointCameraPosition = Vector2.zero;
        checkpointPosition = Vector2.zero;

        activatedCheckpoints.Clear();
    }

    public static bool IsCurrentCheckpoint(Scene scene, Vector2 position)
    {
        return hasCheckpoint &&
            SceneKey(scene) == checkpointScene &&
            checkpointPosition == position;
    }

    // Verifie si ce checkpoint a deja ete active dans le passe.
    public static bool HasActivatedCheckpoint(Scene scene, Vector2 position)
    {
        return SceneKey(scene) == checkpointScene &&
            activatedCheckpoints.Contains(position);
    }

    public void ActivateCheckpoint(Vector2 position)
    {
        if (!isActiveAndEnabled) return;

        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        string newCheckpointScene = SceneKey(gameObject.scene);

        if (checkpointScene != newCheckpointScene)
        {
            activatedCheckpoints.Clear();
        }

        checkpointScene = newCheckpointScene;
        checkpointPosition = position;
        hasCheckpointCamera = false;
        checkpointCameraPosition = Vector2.zero;
        hasCheckpoint = true;

        // Enregistre ce checkpoint dans l'historique.
        activatedCheckpoints.Add(position);
    }

    public void ActivateCheckpoint(Vector2 position, Vector2 cameraPosition)
    {
        if (!isActiveAndEnabled) return;

        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        ActivateCheckpoint(position);
        checkpointCameraPosition = cameraPosition;
        hasCheckpointCamera = true;
    }

    private void Awake()
    {
        if (!hasCheckpoint || SceneKey(gameObject.scene) != checkpointScene)
            return;

        // Restore before normal Start methods initialize the player.
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        Vector3 position = transform.position;
        position.x = checkpointPosition.x;
        position.y = checkpointPosition.y;
        transform.position = position;
        body.position = checkpointPosition;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        Physics2D.SyncTransforms();

        // The camera's Start will read the restored position as its initial target.
        if (hasCheckpointCamera)
        {
            if (cameraController == null)
                cameraController = FindFirstObjectByType<CameraScreenController>();

            if (cameraController != null)
                cameraController.SnapToCheckpoint(checkpointCameraPosition);
            else
                Debug.LogWarning("Checkpoint: no active CameraScreenController found.", this);
        }
    }
}
