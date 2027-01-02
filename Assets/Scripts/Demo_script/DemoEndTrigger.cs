
using UnityEngine;

[DisallowMultipleComponent]
public class DemoEndTrigger : MonoBehaviour
{
    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    [Header("Scene Settings")]
    [SerializeField] private string endingSceneName = "DemoEnding";

    private bool triggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryFinishDemo(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryFinishDemo(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryFinishDemo(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryFinishDemo(collision.collider);
    }

    private void TryFinishDemo(Collider2D other)
    {
        if (triggered || !isActiveAndEnabled)
            return;

        if (ScenePixelTransition.InputLocked)
            return;

        if (!IsPlayer(other))
            return;

        triggered = ScenePixelTransition
            .LoadSceneWithTransition(endingSceneName);
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other == null)
            return false;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag(playerTag))
                return true;

            current = current.parent;
        }

        return false;
    }
}
