using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CoinPickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int coinValue = 1;
    [SerializeField] private AudioClip pickupSFX;
    [SerializeField] private AudioClip[] pickupSFXVariants;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
    private bool collected;

    private Rigidbody2D coinBody;
    private Collider2D pickupCollider;
    private readonly System.Collections.Generic.List<RaycastHit2D> hits = new System.Collections.Generic.List<RaycastHit2D>();
    private Vector2 origin, controlA, controlB, destination;
    private float duration, elapsed, descentSpeed, descentRemaining;
    private LayerMask sceneryLayers;
    private Transform sourceObject;
    private bool followingPath, descending;
    private bool continuing;
    private bool continueUntilGround;
    private float continuationSpeed, continuationRemaining;
    private Vector2 continuationDirection;

    private const float Skin = 0.002f;

    private void Awake()
    {
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
        {
            if (!col.isTrigger) col.enabled = false;
            else if (pickupCollider == null) pickupCollider = col;
        }
        coinBody = GetComponent<Rigidbody2D>();
        if (coinBody == null) coinBody = gameObject.AddComponent<Rigidbody2D>();
        coinBody.bodyType = RigidbodyType2D.Kinematic;
        coinBody.gravityScale = 0f;
        coinBody.linearVelocity = Vector2.zero;
        coinBody.freezeRotation = true;
        if (pickupCollider == null)
            Debug.LogWarning("CoinPickup: a pickup trigger is required.", this);
    }

    public void FollowPath(Vector2 a, Vector2 b, Vector2 end, float seconds,
        float fallSpeed, float maxDescent, LayerMask scenery, Transform source)
    {
        continuing = false;
        continueUntilGround = false;
        origin = coinBody.position;
        controlA = origin + a;
        controlB = origin + b;
        destination = origin + end;
        duration = Mathf.Max(0.02f, seconds);
        descentSpeed = Mathf.Max(0.01f, fallSpeed);
        descentRemaining = Mathf.Max(0f, maxDescent);
        sceneryLayers = scenery;
        sourceObject = source;
        elapsed = 0f;
        descending = false;
        followingPath = pickupCollider != null;
    }

    // Overload: keeps the original FollowPath API available.
    public void FollowPath(Vector2 a, Vector2 b, Vector2 end, float seconds,
        float fallSpeed, float maxDescent, LayerMask scenery, Transform source,
        bool continueToGround, float extraSpeed, float extraDistance)
    {
        FollowPath(a, b, end, seconds, fallSpeed, maxDescent, scenery, source);
        continueUntilGround = continueToGround;
        continuationSpeed = Mathf.Max(0.01f, extraSpeed);
        continuationRemaining = Mathf.Max(0f, extraDistance);
        continuationDirection = GetContinuationDirection(a, b, end);
    }

    public static Vector2 GetContinuationDirection(Vector2 a, Vector2 b, Vector2 end)
    {
        Vector2 tangent = end - b;
        if (tangent.sqrMagnitude < 0.000001f) tangent = end - a;
        if (tangent.sqrMagnitude < 0.000001f) tangent = end;
        if (tangent.sqrMagnitude < 0.000001f) return Vector2.down;
        tangent.Normalize();
        return tangent.y < -0.001f ? tangent : Vector2.down;
    }

    public static Vector2 EvaluatePath(Vector2 start, Vector2 a, Vector2 b, Vector2 end, float t)
    {
        float u = 1f - t;
        return u*u*u*start + 3f*u*u*t*a + 3f*u*t*t*b + t*t*t*end;
    }

    private void FixedUpdate()
    {
        if (collected || pickupCollider == null) return;
        if (followingPath)
        {
            elapsed = Mathf.Min(duration, elapsed + Time.fixedDeltaTime);
            Vector2 target = EvaluatePath(origin, controlA, controlB, destination, elapsed / duration);
            if (MoveChecked(target))
            {
                followingPath = false;
                descending = !collected;
            }
            else if (elapsed >= duration)
            {
                followingPath = false;
                continuing = continueUntilGround && continuationRemaining > 0f;
            }
        }
        else if (continuing)
        {
            float step = Mathf.Min(continuationRemaining, continuationSpeed * Time.fixedDeltaTime);
            if (step <= 0f)
                continuing = false;
            else if (MoveChecked(coinBody.position + continuationDirection * step))
            {
                continuing = false;
                // A vertical cast on the next tick stops on the floor,
                // or slides down after hitting a wall.
                descending = !collected;
            }
            else
                continuationRemaining -= step;
        }
        else if (descending)
        {
            float step = Mathf.Min(descentRemaining, descentSpeed * Time.fixedDeltaTime);
            if (step <= 0f || MoveChecked(coinBody.position + Vector2.down * step))
                descending = false;
            else descentRemaining -= step;
        }
    }

    // Cast the actual pickup shape before moving, including player contacts.
    private bool MoveChecked(Vector2 target)
    {
        Vector2 delta = target - coinBody.position;
        float distance = delta.magnitude;
        if (distance <= 0.000001f) return false;
        Vector2 direction = delta / distance;
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.useLayerMask = false;
        hits.Clear();
        pickupCollider.Cast(direction, filter, hits, distance);
        float obstacleDistance = float.PositiveInfinity;
        float playerDistance = float.PositiveInfinity;
        Collider2D playerHit = null;
        foreach (RaycastHit2D hit in hits)
        {
            Collider2D other = hit.collider;
            if (other == null || other.isTrigger || other.transform.IsChildOf(transform)) continue;
            if (sourceObject != null && other.transform.IsChildOf(sourceObject)) continue;
            if (other.GetComponentInParent<PlayerCoins>() != null)
            {
                if (hit.distance < playerDistance) { playerDistance = hit.distance; playerHit = other; }
                continue;
            }
            if ((sceneryLayers.value & (1 << other.gameObject.layer)) == 0) continue;
            // Ignore surfaces we are moving away from or sliding along.
            if (hit.distance <= Skin && Vector2.Dot(direction, hit.normal) >= -0.001f) continue;
            obstacleDistance = Mathf.Min(obstacleDistance, hit.distance);
        }
        if (playerHit != null && playerDistance <= obstacleDistance)
        {
            TryCollect(playerHit);
            return true;
        }
        bool blocked = obstacleDistance <= distance;
        float travel = blocked ? Mathf.Max(0f, obstacleDistance - Skin) : distance;
        coinBody.MovePosition(coinBody.position + direction * travel);
        return blocked;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider2D other)
    {
        if (collected || other.isTrigger) return;
        PlayerCoins wallet = other.GetComponentInParent<PlayerCoins>();
        if (wallet == null) return;
        collected = true;
        wallet.AddCoins(coinValue);

        CoinPickupEffect pickupEffect = wallet.GetComponent<CoinPickupEffect>();
        if (pickupEffect != null)
            pickupEffect.PlayEffect();

        AudioClip selectedSFX = SelectPickupSFX();

        if (selectedSFX != null)
        {
            GameObject sound = new GameObject("Coin Pickup SFX");
            sound.transform.position = transform.position;
            AudioSource source = sound.AddComponent<AudioSource>();
            source.clip = selectedSFX;
            source.volume = sfxVolume;
            source.spatialBlend = 0f;
            source.Play();
            Destroy(sound, selectedSFX.length);
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private AudioClip SelectPickupSFX()
    {
        // Choisit uniformement parmi les variantes non nulles.
        AudioClip selected = null;
        int validCount = 0;
        if (pickupSFXVariants != null)
        {
            foreach (AudioClip clip in pickupSFXVariants)
            {
                if (clip == null) continue;
                validCount++;
                if (Random.Range(0, validCount) == 0)
                    selected = clip;
            }
        }

        // Conserve le son original si aucune variante n'est renseignee.
        return selected != null ? selected : pickupSFX;
    }
}
