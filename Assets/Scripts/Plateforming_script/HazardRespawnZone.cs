using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class HazardRespawnZone : MonoBehaviour
{
    public Transform respawnPoint;
    public Transform cameraPoint;
    [Min(0)] public float delayBeforeFade = .3f;
    [Min(0)] public float fadeToBlackDuration = .25f;
    [Min(0)] public float blackScreenDuration = .2f;
    [Min(0)] public float fadeFromBlackDuration = .35f;
    private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;
    private void OnTriggerEnter2D(Collider2D other) => Register(other);
    private void OnTriggerStay2D(Collider2D other) => Register(other);
    private void Register(Collider2D other)
    {
        var player = other.GetComponent<PlayerHazardRespawn>();
        if (player != null) player.SetZone(this);
    }
}