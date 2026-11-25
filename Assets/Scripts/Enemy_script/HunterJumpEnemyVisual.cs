using UnityEngine;

public class HunterJumpEnemyVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HunterJumpEnemy enemyAI;
    [SerializeField] private SpriteRenderer spriteRenderer;


    [Header("Behaviour Sprites")]

    [SerializeField] private Sprite searchSprite;

    [SerializeField] private Sprite engageJumpSprite;

    [SerializeField] private Sprite chaseSprite;

    [SerializeField] private Sprite chargeSprite;

    [SerializeField] private Sprite attackJumpSprite;

    [SerializeField] private Sprite attackHitSprite;

    [SerializeField] private Sprite attackMissSprite;

    [SerializeField] private Sprite cooldownSprite;


    private HunterJumpEnemy.EnemyState lastState;


    private void Awake()
    {
        if (enemyAI == null)
        {
            enemyAI =
                GetComponentInParent<HunterJumpEnemy>();
        }


        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }
    }


    private void Start()
    {
        if (enemyAI == null)
        {
            return;
        }


        lastState =
            enemyAI.CurrentState;


        UpdateSprite(
            lastState
        );
    }


    private void Update()
    {
        if (
            enemyAI == null ||
            spriteRenderer == null
        )
        {
            return;
        }


        HunterJumpEnemy.EnemyState currentState =
            enemyAI.CurrentState;


        if (
            currentState ==
            lastState
        )
        {
            return;
        }


        lastState =
            currentState;


        UpdateSprite(
            currentState
        );
    }


    private void UpdateSprite(
        HunterJumpEnemy.EnemyState state
    )
    {
        Sprite newSprite = null;


        switch (state)
        {
            case HunterJumpEnemy.EnemyState.Search:

                newSprite =
                    searchSprite;

                break;


            case HunterJumpEnemy.EnemyState.EngageJump:

                newSprite =
                    engageJumpSprite;

                break;


            case HunterJumpEnemy.EnemyState.Chase:

                newSprite =
                    chaseSprite;

                break;


            case HunterJumpEnemy.EnemyState.ChargeAttack:

                newSprite =
                    chargeSprite;

                break;


            case HunterJumpEnemy.EnemyState.AttackJump:

                newSprite =
                    attackJumpSprite;

                break;


            case HunterJumpEnemy.EnemyState.AttackHit:

                newSprite =
                    attackHitSprite;

                break;


            case HunterJumpEnemy.EnemyState.AttackMiss:

                newSprite =
                    attackMissSprite;

                break;


            case HunterJumpEnemy.EnemyState.Cooldown:

                newSprite =
                    cooldownSprite;

                break;
        }


        if (newSprite != null)
        {
            spriteRenderer.sprite =
                newSprite;
        }
    }
}