using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class BackgroundVisibilityTrigger : MonoBehaviour
{
    [Header("Backgrounds to Show")]
    [SerializeField] private GameObject[] backgroundsToShow = new GameObject[0];

    [Header("Backgrounds to Hide")]
    [SerializeField] private GameObject[] backgroundsToHide = new GameObject[0];

    [Header("Visibility Mode")]
    [Tooltip("Enabled: only changes Renderer visibility, keeping parallax scripts active. Disabled: activates/deactivates entire GameObjects.")]
    [SerializeField] private bool keepBackgroundScriptsActive = true;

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
        // Ignore attack hitboxes and other trigger colliders.
        if (other.isTrigger || other.GetComponentInParent<Player>() == null)
            return;

        // Explicit states, never a toggle. If a target is in both lists,
        // the Show list takes priority.
        SetVisibility(backgroundsToHide, false);
        SetVisibility(backgroundsToShow, true);
    }

    private void SetVisibility(GameObject[] backgrounds, bool visible)
    {
        if (backgrounds == null)
            return;

        foreach (GameObject background in backgrounds)
        {
            if (background == null)
                continue;

            if (keepBackgroundScriptsActive)
            {
                Renderer[] renderers = background.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer backgroundRenderer in renderers)
                    backgroundRenderer.enabled = visible;
            }
            else
            {
                // Do not deactivate this trigger or one of its parents.
                if (!visible && transform.IsChildOf(background.transform))
                {
                    Debug.LogWarning("BackgroundVisibilityTrigger: cannot hide the trigger or its parent GameObject.", this);
                    continue;
                }

                background.SetActive(visible);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null)
            return;

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
        Gizmos.DrawWireCube(box.offset, new Vector3(box.size.x, box.size.y, 0f));
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
