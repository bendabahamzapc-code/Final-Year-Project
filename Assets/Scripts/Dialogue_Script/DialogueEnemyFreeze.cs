using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-140)]
public class DialogueEnemyFreeze : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private GrappleTimeFreeze grappleTimeFreeze;

    [Header("Enemies")]
    [SerializeField] private string enemyTag = "enemi";

    private bool dialogueFrozen;
    private GrappleTimeFreeze blockedGrapple;

    private struct RigidbodyState
    {
        public RigidbodyConstraints2D constraints;
        public Vector2 linearVelocity;
        public float angularVelocity;
    }

    private readonly HashSet<GameObject> frozenEnemies =
        new HashSet<GameObject>();

    private readonly Dictionary<Rigidbody2D, RigidbodyState> frozenBodies =
        new Dictionary<Rigidbody2D, RigidbodyState>();

    private readonly Dictionary<MonoBehaviour, bool> frozenBehaviours =
        new Dictionary<MonoBehaviour, bool>();

    private readonly Dictionary<Animator, float> frozenAnimators =
        new Dictionary<Animator, float>();

    private readonly Dictionary<Collider2D, LayerMask> frozenCallbacks =
        new Dictionary<Collider2D, LayerMask>();

    private void Awake()
    {
        if (dialogueManager == null)
            dialogueManager = GetComponent<DialogueManager>();

        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();

        if (grappleTimeFreeze == null)
            grappleTimeFreeze = FindFirstObjectByType<GrappleTimeFreeze>();
    }

    private void Update()
    {
        bool active = dialogueManager != null &&
            dialogueManager.isActiveAndEnabled &&
            dialogueManager.IsDialogueActive;

        if (active && !dialogueFrozen)
        {
            BeginFreeze();
        }
        else if (!active && dialogueFrozen)
        {
            EndFreeze();
        }
    }

    private void LateUpdate()
    {
        // Recupere les ennemis crees pendant le dialogue,
        // notamment par les spawners et les gestionnaires de salle.
        if (dialogueFrozen)
            FreezeNewEnemies();
    }

    private void BeginFreeze()
    {
        // Le grappin doit restituer ses etats avant notre capture.
        if (grappleTimeFreeze == null)
            grappleTimeFreeze = FindFirstObjectByType<GrappleTimeFreeze>();

        blockedGrapple = grappleTimeFreeze;

        if (blockedGrapple != null)
            blockedGrapple.SetDialogueFreezeActive(true);

        dialogueFrozen = true;
        FreezeNewEnemies();
    }

    private void FreezeNewEnemies()
    {
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(enemyTag))
        {
            if (enemy != null && frozenEnemies.Add(enemy))
                FreezeEnemy(enemy);
        }
    }

    private bool IsExcludedBehaviour(MonoBehaviour behaviour)
    {
        return behaviour == this ||
            behaviour is DialogueManager ||
            behaviour is GrappleTimeFreeze ||
            behaviour is PNJDialogue;
    }

    private void FreezeEnemy(GameObject enemy)
    {
        MonoBehaviour[] behaviours =
            enemy.GetComponentsInChildren<MonoBehaviour>(true);
        Rigidbody2D[] bodies =
            enemy.GetComponentsInChildren<Rigidbody2D>(true);
        Animator[] animators =
            enemy.GetComponentsInChildren<Animator>(true);
        Collider2D[] colliders =
            enemy.GetComponentsInChildren<Collider2D>(true);

        // Capture tous les etats avant les appels OnDisable.
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null || IsExcludedBehaviour(behaviour))
                continue;

            if (!frozenBehaviours.ContainsKey(behaviour))
                frozenBehaviours.Add(behaviour, behaviour.enabled);
        }

        foreach (Rigidbody2D body in bodies)
        {
            if (body == null || body.bodyType == RigidbodyType2D.Static)
                continue;

            if (!frozenBodies.ContainsKey(body))
            {
                frozenBodies.Add(body, new RigidbodyState
                {
                    constraints = body.constraints,
                    linearVelocity = body.linearVelocity,
                    angularVelocity = body.angularVelocity
                });
            }
        }

        foreach (Animator animator in animators)
        {
            if (animator != null && !frozenAnimators.ContainsKey(animator))
                frozenAnimators.Add(animator, animator.speed);
        }

        foreach (Collider2D collider in colliders)
        {
            if (collider != null && !frozenCallbacks.ContainsKey(collider))
                frozenCallbacks.Add(collider, collider.callbackLayers);
        }

        // Conserve la collision physique, mais suspend les evenements
        // OnCollision et OnTrigger du cote ennemi.
        foreach (Collider2D collider in colliders)
        {
            if (collider != null)
                collider.callbackLayers = 0;
        }

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour != null && !IsExcludedBehaviour(behaviour))
                behaviour.enabled = false;
        }

        foreach (Rigidbody2D body in bodies)
        {
            if (body == null || body.bodyType == RigidbodyType2D.Static)
                continue;

            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        foreach (Animator animator in animators)
        {
            if (animator != null)
                animator.speed = 0f;
        }
    }

    private void EndFreeze()
    {
        if (!dialogueFrozen)
            return;

        dialogueFrozen = false;

        foreach (var pair in frozenBodies)
        {
            Rigidbody2D body = pair.Key;
            if (body == null)
                continue;

            body.constraints = pair.Value.constraints;
            if (body.bodyType != RigidbodyType2D.Static)
            {
                body.linearVelocity = pair.Value.linearVelocity;
                body.angularVelocity = pair.Value.angularVelocity;
            }
        }

        foreach (var pair in frozenBehaviours)
        {
            if (pair.Key != null)
                pair.Key.enabled = pair.Value;
        }

        foreach (var pair in frozenAnimators)
        {
            if (pair.Key != null)
                pair.Key.speed = pair.Value;
        }

        foreach (var pair in frozenCallbacks)
        {
            if (pair.Key != null)
                pair.Key.callbackLayers = pair.Value;
        }

        frozenEnemies.Clear();
        frozenBodies.Clear();
        frozenBehaviours.Clear();
        frozenAnimators.Clear();
        frozenCallbacks.Clear();

        // Ne permet un nouveau gel du grappin qu'apres restitution.
        if (blockedGrapple != null)
            blockedGrapple.SetDialogueFreezeActive(false);

        blockedGrapple = null;
    }

    private void OnDisable()
    {
        EndFreeze();
    }
}
