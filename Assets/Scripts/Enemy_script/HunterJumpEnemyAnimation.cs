using UnityEngine;

// Observe l'IA sans modifier son état, sa physique ou ses attaques.
[DisallowMultipleComponent]
[RequireComponent(typeof(HunterJumpEnemy))]
[DefaultExecutionOrder(100)]
public class HunterJumpEnemyAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HunterJumpEnemy enemy;
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyDeathController deathController;

    [Header("Animator States - Base Layer")]
    [Tooltip("Noms des ETATS de l'Animator, pas nécessairement des fichiers .anim. Un champ vide conserve l'état visuel précédent.")]
    [SerializeField] private string search = "Search";
    [SerializeField] private string engageJump = "EngageJump";
    [SerializeField] private string chase = "Chase";
    [SerializeField] private string chargeAttack = "ChargeAttack";
    [SerializeField] private string attackJump = "AttackJump";
    [SerializeField] private string attackHit = "AttackHit";
    [SerializeField] private string attackMiss = "AttackMiss";
    [SerializeField] private string cooldown = "Cooldown";

    [Header("Optional Death Animation")]
    [Tooltip("Laisser vide pour figer le sprite animé à la mort. Sinon, nom de l'état de mort.")]
    [SerializeField] private string death = "";

    private bool hasObservedState;
    private HunterJumpEnemy.EnemyState previousState;
    private bool deathHandled;
    private bool hasPlayedState;
    private int lastPlayedHash;
    private bool frozenByThisScript;
    private float savedAnimatorSpeed;

    private void Awake()
    {
        if (enemy == null) enemy = GetComponent<HunterJumpEnemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (deathController == null) deathController = GetComponent<EnemyDeathController>();
    }

    private void OnEnable()
    {
        hasObservedState = false;
        deathHandled = false;
        hasPlayedState = false;
    }

    private void Update()
    {
        if (enemy == null || animator == null || !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null || animator.layerCount == 0)
            return;

        // La mort a priorité sur les états normaux de l'IA.
        if (deathController != null && deathController.DeathStarted)
        {
            if (!deathHandled)
            {
                deathHandled = true;
                if (!TryPlayState(death, true)) FreezeAnimator();
            }
            return;
        }

        // Prend aussi en charge une éventuelle réutilisation de l'ennemi.
        if (deathHandled)
        {
            RestoreAnimatorSpeed();
            deathHandled = false;
            hasObservedState = false;
            hasPlayedState = false;
        }

        HunterJumpEnemy.EnemyState current = enemy.CurrentState;
        if (hasObservedState && previousState == current) return;

        previousState = current;
        hasObservedState = true;
        TryPlayState(GetStateName(current), false);
    }

    private string GetStateName(HunterJumpEnemy.EnemyState state)
    {
        switch (state)
        {
            case HunterJumpEnemy.EnemyState.Search: return search;
            case HunterJumpEnemy.EnemyState.EngageJump: return engageJump;
            case HunterJumpEnemy.EnemyState.Chase: return chase;
            case HunterJumpEnemy.EnemyState.ChargeAttack: return chargeAttack;
            case HunterJumpEnemy.EnemyState.AttackJump: return attackJump;
            case HunterJumpEnemy.EnemyState.AttackHit: return attackHit;
            case HunterJumpEnemy.EnemyState.AttackMiss: return attackMiss;
            case HunterJumpEnemy.EnemyState.Cooldown: return cooldown;
            default: return null;
        }
    }

    private bool TryPlayState(string stateName, bool forceRestart)
    {
        if (string.IsNullOrWhiteSpace(stateName)) return false;

        stateName = stateName.Trim();
        string prefix = animator.GetLayerName(0) + ".";
        string fullName = stateName.StartsWith(prefix, System.StringComparison.Ordinal)
            ? stateName : prefix + stateName;
        int hash = Animator.StringToHash(fullName);

        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning("HunterJumpEnemyAnimation : état Animator introuvable : " + fullName, this);
            return false;
        }

        // Ne redémarre pas une animation chaque frame, ni lors du passage
        // entre deux comportements qui utilisent volontairement le même état.
        if (!forceRestart && hasPlayedState && lastPlayedHash == hash) return true;

        animator.Play(hash, 0, 0f);
        lastPlayedHash = hash;
        hasPlayedState = true;
        return true;
    }

    private void FreezeAnimator()
    {
        if (frozenByThisScript) return;
        savedAnimatorSpeed = animator.speed;
        animator.speed = 0f;
        frozenByThisScript = true;
    }

    private void RestoreAnimatorSpeed()
    {
        if (!frozenByThisScript) return;
        if (animator != null) animator.speed = savedAnimatorSpeed;
        frozenByThisScript = false;
    }

    private void OnDisable()
    {
        RestoreAnimatorSpeed();
    }
}
