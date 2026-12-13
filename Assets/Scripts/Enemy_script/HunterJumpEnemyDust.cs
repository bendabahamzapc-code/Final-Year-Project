using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HunterJumpEnemy), typeof(Rigidbody2D))]
public class HunterJumpEnemyDust : MonoBehaviour
{
    [Header("Ground Detection - same as HunterJumpEnemy")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.15f;

    [Header("Spawn Points")]
    [SerializeField] private Transform leftSpawnPoint;
    [SerializeField] private Transform rightSpawnPoint;
    [SerializeField, Min(0f)] private float fallbackSideOffset = 0.25f;

    [Header("Triggers")]
    [SerializeField] private bool dustOnLanding = true;
    [SerializeField] private bool attackJumpDust = true;

    [Header("Dust Appearance")]
    [SerializeField] private Sprite dustSprite;
    [SerializeField] private Color dustColor = Color.white;
    [SerializeField, Min(0f)] private float startScale = 0.8f;
    [SerializeField, Min(0f)] private float endScale = 1.2f;
    [SerializeField] private bool flipLeftDust = true;
    [SerializeField] private SpriteRenderer sortingReference;
    [SerializeField] private int sortingOrderOffset = 1;
    [SerializeField] private Material dustMaterial;

    [Header("Dust Movement")]
    [SerializeField, Min(0.01f)] private float lifetime = 0.35f;
    [SerializeField, Min(0f)] private float horizontalSpeed = 1.5f;
    [SerializeField, Min(0f)] private float upwardSpeed = 0.25f;
    [SerializeField] private bool fadeOut = true;

    private HunterJumpEnemy enemy;
    private Rigidbody2D rb;
    private EnemyDeathController deathController;
    private HunterJumpEnemy.EnemyState lastState;
    private bool hasLastState;
    private bool trackingJump;
    private bool hasLeftGround;

    private class DustPuff
    {
        public SpriteRenderer renderer;
        public Vector3 origin;
        public float direction;
        public float age;
        public float duration;
        public float speedX;
        public float speedY;
        public float initialScale;
        public float finalScale;
        public Color color;
        public bool fade;
    }

    private readonly List<DustPuff> puffs = new List<DustPuff>();

    private void Awake()
    {
        enemy = GetComponent<HunterJumpEnemy>();
        rb = GetComponent<Rigidbody2D>();
        deathController = GetComponent<EnemyDeathController>();
        if (sortingReference == null)
            sortingReference = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnEnable()
    {
        hasLastState = false;
        trackingJump = false;
        hasLeftGround = false;
    }

    private void Start()
    {
        if (groundCheck == null || groundLayer.value == 0)
            Debug.LogWarning("HunterJumpEnemyDust : assigne Ground Check et Ground Layer comme dans l'IA.", this);
        if (dustSprite == null)
            Debug.LogWarning("HunterJumpEnemyDust : assigne Dust Sprite.", this);
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        UpdatePuffs(Time.deltaTime);

        if (enemy == null || rb == null || !enemy.isActiveAndEnabled ||
            (deathController != null && deathController.DeathStarted))
        {
            trackingJump = false;
            hasLastState = false;
            return;
        }

        var state = enemy.CurrentState;
        bool enteredState = !hasLastState || state != lastState;
        lastState = state;
        hasLastState = true;

        bool selectedJump =
            attackJumpDust && state == HunterJumpEnemy.EnemyState.AttackJump;
        bool grounded = groundCheck != null &&
            Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;

        if (enteredState && selectedJump)
        {
            trackingJump = true;
            hasLeftGround = !grounded;
            // Memorise le saut d'attaque sans creer de poussiere au decollage.
        }

        if (!trackingJump || groundCheck == null) return;

        if (!grounded)
            hasLeftGround = true;

        // Reste actif meme si AttackJump devient AttackHit en plein vol.
        // Exige un vrai depart du sol pour ne pas declencher deux fois au decollage.
        if (hasLeftGround && grounded && rb.linearVelocity.y <= 0.1f)
        {
            trackingJump = false;
            hasLeftGround = false;
            if (dustOnLanding) SpawnPair();
        }
    }

    private void SpawnPair()
    {
        if (dustSprite == null) return;
        Vector3 center = groundCheck != null ? groundCheck.position : transform.position;
        Vector3 left = leftSpawnPoint != null ? leftSpawnPoint.position : center + Vector3.left * fallbackSideOffset;
        Vector3 right = rightSpawnPoint != null ? rightSpawnPoint.position : center + Vector3.right * fallbackSideOffset;
        // Les deux nuages partent vers l'exterieur, meme si le visuel est retourne.
        if (left.x > right.x)
        {
            Vector3 temp = left;
            left = right;
            right = temp;
        }
        SpawnPuff(left, -1f);
        SpawnPuff(right, 1f);
    }

    private void SpawnPuff(Vector3 position, float direction)
    {
        GameObject go = new GameObject("EnemyDust");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * startScale;
        // Pas de parent : le nuage reste dans le monde quand l'ennemi bouge.
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dustSprite;
        sr.color = dustColor;
        sr.flipX = flipLeftDust && direction < 0f;
        if (sortingReference != null)
        {
            sr.sortingLayerID = sortingReference.sortingLayerID;
            sr.sortingOrder = Mathf.Clamp(sortingReference.sortingOrder + sortingOrderOffset, -32768, 32767);
        }
        if (dustMaterial != null) sr.sharedMaterial = dustMaterial;
        puffs.Add(new DustPuff
        {
            renderer = sr, origin = position, direction = direction,
            duration = Mathf.Max(0.01f, lifetime), speedX = horizontalSpeed,
            speedY = upwardSpeed, initialScale = startScale, finalScale = endScale,
            color = dustColor, fade = fadeOut
        });
        // Filet de securite si le composant est interrompu.
        Destroy(go, Mathf.Max(0.01f, lifetime) + 0.1f);
    }

    private void UpdatePuffs(float dt)
    {
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            DustPuff p = puffs[i];
            if (p.renderer == null)
            {
                puffs.RemoveAt(i);
                continue;
            }
            p.age += dt;
            float t = Mathf.Clamp01(p.age / p.duration);
            if (t >= 1f)
            {
                Destroy(p.renderer.gameObject);
                puffs.RemoveAt(i);
                continue;
            }
            // Ralentissement progressif de la dispersion horizontale.
            float travelTime = p.duration * (t - 0.5f * t * t);
            p.renderer.transform.position = p.origin + new Vector3(
                p.direction * p.speedX * travelTime, p.speedY * p.age, 0f);
            p.renderer.transform.localScale = Vector3.one * Mathf.Lerp(p.initialScale, p.finalScale, t);
            Color c = p.color;
            if (p.fade) c.a *= 1f - t;
            p.renderer.color = c;
        }
    }

    private void OnDisable()
    {
        // Ne laisse pas de sprites orphelins si l'ennemi est supprime/desactive.
        foreach (DustPuff p in puffs)
            if (p.renderer != null) Destroy(p.renderer.gameObject);
        puffs.Clear();
        trackingJump = false;
        hasLastState = false;
    }
}
