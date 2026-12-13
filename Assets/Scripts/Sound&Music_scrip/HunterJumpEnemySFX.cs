using UnityEngine;

// Effets sonores independants : aucune modification de l'IA ou de la physique.
[DisallowMultipleComponent]
[RequireComponent(typeof(HunterJumpEnemy), typeof(Rigidbody2D), typeof(AudioSource))]
public class HunterJumpEnemySFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AudioSource audioSource;

    [Header("Player Detected")]
    [SerializeField] private AudioClip detectionSound;
    [SerializeField, Range(0f, 1f)] private float detectionVolume = 1f;

    [Header("Attack Charge")]
    [SerializeField] private AudioClip chargeSound;
    [SerializeField, Range(0f, 1f)] private float chargeVolume = 1f;

    [Header("Chase")]
    [SerializeField] private AudioClip chaseSound;
    [SerializeField, Range(0f, 1f)] private float chaseVolume = 1f;
    [SerializeField] private bool loopChaseSound = true;

    [Header("Attack Jump")]
    [SerializeField] private AudioClip attackJumpSound;
    [SerializeField, Range(0f, 1f)] private float attackJumpVolume = 1f;

    [Header("Landing")]
    [SerializeField] private AudioClip landingSound;
    [SerializeField, Range(0f, 1f)] private float landingVolume = 1f;
    [SerializeField] private bool attackJumpLanding = true;
    [SerializeField] private bool engageJumpLanding = false;

    [Header("Ground Detection - same as HunterJumpEnemy")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.15f;

    private HunterJumpEnemy enemy;
    private Rigidbody2D rb;
    private EnemyDeathController deathController;
    private HunterJumpEnemy.EnemyState previousState;
    private bool hasPreviousState;
    private bool trackingJump;
    private bool hasLeftGround;
    private AudioSource chaseAudioSource;
    private bool chasePaused;

    private void Awake()
    {
        enemy = GetComponent<HunterJumpEnemy>();
        rb = GetComponent<Rigidbody2D>();
        deathController = GetComponent<EnemyDeathController>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        ResetTracking();
    }

    private void Start()
    {
        if ((attackJumpLanding || engageJumpLanding) &&
            (groundCheck == null || groundLayer.value == 0))
        {
            Debug.LogWarning("HunterJumpEnemySFX : assigne Ground Check et Ground Layer comme dans l'IA.", this);
        }
    }

    private void LateUpdate()
    {
        if (enemy == null || rb == null || !enemy.isActiveAndEnabled ||
            (deathController != null && deathController.DeathStarted))
        {
            ResetTracking();
            return;
        }

        if (Time.deltaTime <= 0f)
        {
            if (chaseAudioSource != null && chaseAudioSource.isPlaying)
            {
                chaseAudioSource.Pause();
                chasePaused = true;
            }
            return;
        }

        if (chasePaused)
        {
            if (chaseAudioSource != null && enemy.CurrentState == HunterJumpEnemy.EnemyState.Chase)
                chaseAudioSource.UnPause();
            chasePaused = false;
        }

        var state = enemy.CurrentState;
        bool enteredState = !hasPreviousState || previousState != state;
        previousState = state;
        hasPreviousState = true;

        bool grounded = groundCheck != null &&
            Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;

        if (enteredState)
        {
            if (state == HunterJumpEnemy.EnemyState.Chase)
                StartChaseSound();
            else
                StopChaseSound();

            if (state == HunterJumpEnemy.EnemyState.AttackJump)
                PlaySound(attackJumpSound, attackJumpVolume);

            if (state == HunterJumpEnemy.EnemyState.EngageJump)
                PlaySound(detectionSound, detectionVolume);
            else if (state == HunterJumpEnemy.EnemyState.ChargeAttack)
                PlaySound(chargeSound, chargeVolume);

            // Un nouveau saut annule tout suivi precedent.
            if (state == HunterJumpEnemy.EnemyState.AttackJump ||
                state == HunterJumpEnemy.EnemyState.EngageJump)
            {
                trackingJump = groundCheck != null &&
                    ((state == HunterJumpEnemy.EnemyState.AttackJump && attackJumpLanding) ||
                     (state == HunterJumpEnemy.EnemyState.EngageJump && engageJumpLanding));
                hasLeftGround = trackingJump && !grounded;
            }
        }

        if (!trackingJump || groundCheck == null) return;

        if (!grounded) hasLeftGround = true;

        // AttackHit peut commencer en plein vol : attendre le vrai retour au sol.
        // Ne jouer qu'une seule fois, apres avoir quitte le sol.
        if (hasLeftGround && grounded && rb.linearVelocity.y <= 0.1f)
        {
            trackingJump = false;
            hasLeftGround = false;
            PlaySound(landingSound, landingVolume);
        }
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource != null && audioSource.isActiveAndEnabled && clip != null)
            audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    // Source independante pour arreter la poursuite sans couper les autres SFX.
    private void StartChaseSound()
    {
        StopChaseSound();
        if (chaseSound == null || audioSource == null || !audioSource.isActiveAndEnabled)
            return;

        if (chaseAudioSource == null)
        {
            chaseAudioSource = audioSource.gameObject.AddComponent<AudioSource>();
            chaseAudioSource.playOnAwake = false;
        }

        chaseAudioSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        chaseAudioSource.spatialBlend = audioSource.spatialBlend;
        chaseAudioSource.rolloffMode = audioSource.rolloffMode;
        chaseAudioSource.minDistance = audioSource.minDistance;
        chaseAudioSource.maxDistance = audioSource.maxDistance;
        chaseAudioSource.dopplerLevel = audioSource.dopplerLevel;
        chaseAudioSource.spread = audioSource.spread;
        chaseAudioSource.panStereo = audioSource.panStereo;
        chaseAudioSource.pitch = audioSource.pitch;
        chaseAudioSource.priority = audioSource.priority;
        chaseAudioSource.mute = audioSource.mute;
        chaseAudioSource.volume = audioSource.volume * Mathf.Clamp01(chaseVolume);
        chaseAudioSource.clip = chaseSound;
        chaseAudioSource.loop = loopChaseSound;
        chaseAudioSource.Play();
    }

    private void StopChaseSound()
    {
        chasePaused = false;
        if (chaseAudioSource != null)
            chaseAudioSource.Stop();
    }

    private void OnDestroy()
    {
        if (chaseAudioSource != null)
            Destroy(chaseAudioSource);
    }

    private void ResetTracking()
    {
        StopChaseSound();
        hasPreviousState = false;
        trackingJump = false;
        hasLeftGround = false;
    }

    private void OnDisable()
    {
        ResetTracking();
    }
}
