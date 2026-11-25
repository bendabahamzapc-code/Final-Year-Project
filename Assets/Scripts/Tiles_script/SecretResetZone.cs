using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SecretResetZone : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField]
    private SecretAreaController secretArea;

    private Collider2D zoneCollider;

    private void Awake()
    {
        zoneCollider =
            GetComponent<Collider2D>();

        if (secretArea == null)
        {
            secretArea =
                GetComponentInParent<SecretAreaController>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (secretArea == null)
        {
            return;
        }

        Transform playerRoot =
            GetPlayerRoot(other);

        if (playerRoot == null)
        {
            return;
        }

        /*
         * Sécurité :
         * si un collider secondaire du Player sort
         * mais que le Player lui-même est toujours
         * dans la zone, on ne reset pas.
         */
        if (
            zoneCollider != null &&
            zoneCollider.OverlapPoint(
                playerRoot.position
            )
        )
        {
            return;
        }

        secretArea.ResetSecret();
    }

    private Transform GetPlayerRoot(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            return other.transform.root;
        }

        Transform root =
            other.transform.root;

        if (
            root != null &&
            root.CompareTag("Player")
        )
        {
            return root;
        }

        return null;
    }
}