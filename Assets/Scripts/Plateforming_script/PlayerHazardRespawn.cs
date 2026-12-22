using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Player), typeof(PlayerHealth), typeof(Rigidbody2D))]
public class PlayerHazardRespawn : MonoBehaviour
{
    [SerializeField] private HazardRespawnZone initialZone;
    [SerializeField] private Image blackScreen;
    [SerializeField] private CameraScreenController cameraController;
    private HazardRespawnZone zone;
    private Player player;
    private PlayerHealth health;
    private Rigidbody2D rb;
    private GameInput input;
    private bool frozen;
    private RigidbodyConstraints2D oldConstraints;
    public bool IsRespawning { get; private set; }
    private void Awake()
    {
        player = GetComponent<Player>();
        health = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
        zone = initialZone;
        if (blackScreen != null) { blackScreen.raycastTarget = false; Alpha(0); }
    }
    public void SetZone(HazardRespawnZone value)
    {
        if (!IsRespawning && value.respawnPoint != null) zone = value;
    }
    public void BeginRespawn()
    {
        if (IsRespawning || health.IsDead) return;
        if (zone == null || zone.respawnPoint == null || blackScreen == null)
        { Debug.LogError("Respawn: zone, point ou Black Screen manquant.", this); return; }
        IsRespawning = true;
        health.SetHazardRespawnProtection(true);
        input = GameInput.Instance;
        if (input != null) input.SetHazardInputLocked(true);
        player.SetHazardRespawnLocked(true);
        StartCoroutine(Sequence(zone));
    }
    private IEnumerator Sequence(HazardRespawnZone destination)
    {
        yield return new WaitForSecondsRealtime(destination.delayBeforeFade);
        yield return Fade(0, 1, destination.fadeToBlackDuration);
        oldConstraints = rb.constraints;
        frozen = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        rb.position = destination.respawnPoint.position;
        transform.position = new Vector3(destination.respawnPoint.position.x, destination.respawnPoint.position.y, transform.position.z);
        Physics2D.SyncTransforms();
        if (cameraController != null) cameraController.SnapAfterHazardRespawn(destination.cameraPoint);
        yield return new WaitForSecondsRealtime(destination.blackScreenDuration);
        yield return Fade(1, 0, destination.fadeFromBlackDuration);
        Release();
    }
    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Alpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        Alpha(to);
    }
    private void Alpha(float alpha) { if (blackScreen != null) blackScreen.color = new Color(0,0,0,alpha); }
    private void Release()
    {
        if (!IsRespawning) return;
        if (frozen && rb != null) { rb.constraints = oldConstraints; rb.linearVelocity = Vector2.zero; frozen = false; }
        if (player != null) player.SetHazardRespawnLocked(false);
        if (health != null) health.SetHazardRespawnProtection(false);
        if (input != null) input.SetHazardInputLocked(false);
        Alpha(0);
        IsRespawning = false;
    }
    private void OnDisable() { StopAllCoroutines(); Release(); }
}
