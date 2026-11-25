using UnityEngine;

public class SecretDiscoveryTrigger : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField]
    private SecretAreaController secretArea;

    private void Awake()
    {
        if (secretArea == null)
        {
            secretArea =
                GetComponentInParent<SecretAreaController>();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (secretArea == null)
        {
            return;
        }

        if (!IsPlayer(other))
        {
            return;
        }

        secretArea.RevealSecret();
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            return true;
        }

        Transform root =
            other.transform.root;

        return
            root != null &&
            root.CompareTag("Player");
    }
}