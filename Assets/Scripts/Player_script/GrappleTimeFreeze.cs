using System.Collections.Generic;
using UnityEngine;

public class GrappleTimeFreeze : MonoBehaviour
{
    // =====================================================
    // SETTINGS
    // =====================================================

    [Header("Mechanic")]
    [SerializeField] private bool mechanicEnabled = true;


    [Header("Grapple")]
    [Tooltip("Le vrai Grapple Line du Player, pas le Preview Line.")]
    [SerializeField] private LineRenderer grappleLine;


    [Header("Resume On Player Collision")]
    [SerializeField] private bool resumeOnCollision = true;

    [SerializeField]
    private LayerMask resumeCollisionLayers = ~0;


    [Header("World Freeze")]
    [SerializeField] private bool freezeRigidbodies = true;
    [SerializeField] private bool freezeGameplayBehaviours = true;
    [SerializeField] private bool freezeAnimators = true;


    [Header("Objects That Must Keep Working")]
    [SerializeField]
    private Transform[] additionalExcludedRoots;


    // =====================================================
    // STATE
    // =====================================================

    private bool worldFrozen;

    private bool dialogueFreezeActive;

    private bool grappleWasCharging;

    /*
     * Frame exacte pendant laquelle
     * le grab a été lancé.
     */
    private int grappleLaunchFrame = -1;


    // =====================================================
    // RIGIDBODY STATE
    // =====================================================

    private class RigidbodyState
    {
        public RigidbodyConstraints2D constraints;
        public Vector2 linearVelocity;
        public float angularVelocity;
    }


    private readonly Dictionary<Rigidbody2D, RigidbodyState>
        frozenRigidbodies =
            new Dictionary<Rigidbody2D, RigidbodyState>();


    // =====================================================
    // BEHAVIOURS
    // =====================================================

    private readonly List<MonoBehaviour>
        frozenBehaviours =
            new List<MonoBehaviour>();


    // =====================================================
    // ANIMATORS
    // =====================================================

    private readonly Dictionary<Animator, float>
        frozenAnimators =
            new Dictionary<Animator, float>();


    // =====================================================
    // PUBLIC
    // =====================================================

    public bool IsWorldFrozen
    {
        get
        {
            return worldFrozen;
        }
    }


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        if (grappleLine == null)
        {
            grappleLine =
                GetComponent<LineRenderer>();
        }
    }


    private void Update()
    {
        // Le dialogue est prioritaire sur le gel du grappin.
        if (dialogueFreezeActive)
        {
            return;
        }

        // =================================================
        // MECHANIC DISABLED
        // =================================================

        if (!mechanicEnabled)
        {
            if (worldFrozen)
            {
                ResumeWorld();
            }

            grappleWasCharging = false;
            grappleLaunchFrame = -1;

            return;
        }


        if (GameInput.Instance == null)
        {
            return;
        }


        // =================================================
        // GRAPPLE BUTTON PRESSED
        // =================================================

        if (
            GameInput.Instance.GrapplePressedThisFrame
        )
        {
            /*
             * Le joueur commence à charger.
             *
             * IMPORTANT :
             * le monde continue normalement ici.
             */
            grappleWasCharging = true;
        }


        // =================================================
        // GRAPPLE BUTTON RELEASED
        // =================================================

        if (
            GameInput.Instance.GrappleReleasedThisFrame
        )
        {
            /*
             * On ne lance notre mécanique
             * que si le joueur avait réellement
             * commencé à charger.
             */
            if (
                grappleWasCharging &&
                Time.timeScale > 0f
            )
            {
                /*
                 * C'EST ICI que le monde se fige.
                 *
                 * Donc uniquement au lancement,
                 * jamais pendant la charge.
                 */
                FreezeWorld();

                /*
                 * On mémorise cette frame.
                 *
                 * Ça empêche de vérifier immédiatement
                 * le LineRenderer avant que Player.cs
                 * ait exécuté FireGrapple().
                 */
                grappleLaunchFrame =
                    Time.frameCount;
            }

            grappleWasCharging = false;
        }
    }


    private void LateUpdate()
    {
        if (!mechanicEnabled)
        {
            return;
        }


        if (!worldFrozen)
        {
            return;
        }


        /*
         * TRÈS IMPORTANT :
         *
         * On ne vérifie JAMAIS la fin du grab
         * pendant la même frame que son lancement.
         */
        if (
            Time.frameCount <=
            grappleLaunchFrame
        )
        {
            return;
        }


        /*
         * À partir de la frame suivante :
         *
         * si Player.cs a désactivé Grapple Line,
         * ça signifie que le grab s'est terminé.
         */
        if (!IsGrappleLineActive())
        {
            ResumeWorld();

            grappleLaunchFrame = -1;
        }
    }


    private void OnDisable()
    {
        if (worldFrozen)
        {
            ResumeWorld();
        }
    }


    private void OnDestroy()
    {
        if (worldFrozen)
        {
            ResumeWorld();
        }
    }


    // =====================================================
    // GRAPPLE
    // =====================================================

    private bool IsGrappleLineActive()
    {
        return
            grappleLine != null &&
            grappleLine.enabled;
    }


    // =====================================================
    // FREEZE WORLD
    // =====================================================

    private void FreezeWorld()
    {
        if (worldFrozen)
        {
            return;
        }


        worldFrozen = true;


        // =================================================
        // SCRIPTS
        // =================================================

        if (freezeGameplayBehaviours)
        {
            FreezeGameplayBehaviours();
        }


        // =================================================
        // PHYSICS
        // =================================================

        if (freezeRigidbodies)
        {
            FreezeRigidbodies();
        }


        // =================================================
        // ANIMATIONS
        // =================================================

        if (freezeAnimators)
        {
            FreezeAnimators();
        }
    }


    // =====================================================
    // FREEZE RIGIDBODIES
    // =====================================================

    private void FreezeRigidbodies()
    {
        Rigidbody2D[] rigidbodies =
            FindObjectsByType<Rigidbody2D>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );


        foreach (
            Rigidbody2D body
            in rigidbodies
        )
        {
            if (body == null)
            {
                continue;
            }


            /*
             * Le Player doit continuer
             * de fonctionner.
             */
            if (
                IsPlayerObject(
                    body.transform
                )
            )
            {
                continue;
            }


            if (
                IsAdditionalExcludedObject(
                    body.transform
                )
            )
            {
                continue;
            }


            /*
             * Static ne bouge déjà pas.
             */
            if (
                body.bodyType ==
                RigidbodyType2D.Static
            )
            {
                continue;
            }


            RigidbodyState state =
                new RigidbodyState
                {
                    constraints =
                        body.constraints,

                    linearVelocity =
                        body.linearVelocity,

                    angularVelocity =
                        body.angularVelocity
                };


            frozenRigidbodies.Add(
                body,
                state
            );


            body.linearVelocity =
                Vector2.zero;

            body.angularVelocity =
                0f;

            body.constraints =
                RigidbodyConstraints2D.FreezeAll;
        }
    }


    // =====================================================
    // FREEZE GAMEPLAY SCRIPTS
    // =====================================================

    private void FreezeGameplayBehaviours()
    {
        MonoBehaviour[] behaviours =
            FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );


        foreach (
            MonoBehaviour behaviour
            in behaviours
        )
        {
            if (behaviour == null)
            {
                continue;
            }


            if (!behaviour.enabled)
            {
                continue;
            }


            /*
             * Ne jamais se désactiver soi-même.
             */
            if (behaviour == this)
            {
                continue;
            }


            /*
             * Tout ce qui appartient au Player
             * continue de fonctionner.
             */
            if (
                IsPlayerObject(
                    behaviour.transform
                )
            )
            {
                continue;
            }


            if (
                IsAdditionalExcludedObject(
                    behaviour.transform
                )
            )
            {
                continue;
            }


            /*
             * UI / Pause Menu restent actifs.
             */
            if (
                behaviour.GetComponentInParent<Canvas>()
                != null
            )
            {
                continue;
            }


            /*
             * Input doit continuer.
             */
            if (behaviour is GameInput)
            {
                continue;
            }


            /*
             * On ne gèle que les scripts
             * liés aux objets physiques du jeu.
             */
            if (
                !IsGameplayPhysicsBehaviour(
                    behaviour
                )
            )
            {
                continue;
            }


            frozenBehaviours.Add(
                behaviour
            );


            behaviour.enabled =
                false;
        }
    }


    private bool IsGameplayPhysicsBehaviour(
        MonoBehaviour behaviour
    )
    {
        if (
            behaviour.GetComponent<Rigidbody2D>()
            != null
        )
        {
            return true;
        }


        if (
            behaviour.GetComponent<Collider2D>()
            != null
        )
        {
            return true;
        }


        if (
            behaviour
            .GetComponentInChildren<Rigidbody2D>(
                true
            ) != null
        )
        {
            return true;
        }


        if (
            behaviour
            .GetComponentInChildren<Collider2D>(
                true
            ) != null
        )
        {
            return true;
        }


        return false;
    }


    // =====================================================
    // FREEZE ANIMATORS
    // =====================================================

    private void FreezeAnimators()
    {
        Animator[] animators =
            FindObjectsByType<Animator>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );


        foreach (
            Animator animator
            in animators
        )
        {
            if (animator == null)
            {
                continue;
            }


            if (
                IsPlayerObject(
                    animator.transform
                )
            )
            {
                continue;
            }


            if (
                IsAdditionalExcludedObject(
                    animator.transform
                )
            )
            {
                continue;
            }


            if (
                animator.GetComponentInParent<Canvas>()
                != null
            )
            {
                continue;
            }


            frozenAnimators.Add(
                animator,
                animator.speed
            );


            animator.speed = 0f;
        }
    }


    // =====================================================
    // RESUME WORLD
    // =====================================================

    private void ResumeWorld()
    {
        if (!worldFrozen)
        {
            return;
        }


        worldFrozen = false;


        // =================================================
        // RESTORE RIGIDBODIES
        // =================================================

        foreach (
            KeyValuePair<Rigidbody2D, RigidbodyState>
            pair
            in frozenRigidbodies
        )
        {
            Rigidbody2D body =
                pair.Key;

            RigidbodyState state =
                pair.Value;


            if (body == null)
            {
                continue;
            }


            body.constraints =
                state.constraints;

            body.linearVelocity =
                state.linearVelocity;

            body.angularVelocity =
                state.angularVelocity;
        }


        frozenRigidbodies.Clear();


        // =================================================
        // RESTORE SCRIPTS
        // =================================================

        foreach (
            MonoBehaviour behaviour
            in frozenBehaviours
        )
        {
            if (behaviour == null)
            {
                continue;
            }


            behaviour.enabled = true;
        }


        frozenBehaviours.Clear();


        // =================================================
        // RESTORE ANIMATORS
        // =================================================

        foreach (
            KeyValuePair<Animator, float>
            pair
            in frozenAnimators
        )
        {
            Animator animator =
                pair.Key;


            if (animator == null)
            {
                continue;
            }


            animator.speed =
                pair.Value;
        }


        frozenAnimators.Clear();
    }


    // =====================================================
    // PLAYER COLLISION
    // =====================================================

    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (
            ShouldResumeFromCollision(
                collision.gameObject
            )
        )
        {
            ResumeWorld();

            grappleLaunchFrame = -1;
        }
    }


    private void OnTriggerEnter2D(
        Collider2D collision
    )
    {
        if (
            ShouldResumeFromCollision(
                collision.gameObject
            )
        )
        {
            ResumeWorld();

            grappleLaunchFrame = -1;
        }
    }


    private bool ShouldResumeFromCollision(
        GameObject touchedObject
    )
    {
        if (!mechanicEnabled)
        {
            return false;
        }


        if (!worldFrozen)
        {
            return false;
        }


        if (!resumeOnCollision)
        {
            return false;
        }


        if (touchedObject == null)
        {
            return false;
        }


        int objectLayer =
            1 << touchedObject.layer;


        if (
            (
                resumeCollisionLayers.value &
                objectLayer
            ) == 0
        )
        {
            return false;
        }


        return true;
    }


    // =====================================================
    // PLAYER EXCLUSION
    // =====================================================

    private bool IsPlayerObject(
        Transform objectTransform
    )
    {
        if (objectTransform == null)
        {
            return false;
        }


        return
            objectTransform == transform ||
            objectTransform.IsChildOf(
                transform
            );
    }


    // =====================================================
    // OTHER EXCLUSIONS
    // =====================================================

    private bool IsAdditionalExcludedObject(
        Transform objectTransform
    )
    {
        if (objectTransform == null)
        {
            return false;
        }


        if (additionalExcludedRoots == null)
        {
            return false;
        }


        foreach (
            Transform excludedRoot
            in additionalExcludedRoots
        )
        {
            if (excludedRoot == null)
            {
                continue;
            }


            if (
                objectTransform ==
                excludedRoot ||

                objectTransform.IsChildOf(
                    excludedRoot
                )
            )
            {
                return true;
            }
        }


        return false;
    }


    // =====================================================
    // ENABLE / DISABLE
    // =====================================================

    public void SetDialogueFreezeActive(bool active)
    {
        dialogueFreezeActive = active;

        if (!active)
            return;

        // Libere les etats sauvegardes par le grappin AVANT
        // que le gestionnaire de dialogue ne capture les siens.
        if (worldFrozen)
        {
            ResumeWorld();
        }

        grappleWasCharging = false;
        grappleLaunchFrame = -1;
    }


    public void SetMechanicEnabled(
        bool enabledValue
    )
    {
        mechanicEnabled =
            enabledValue;


        if (
            !mechanicEnabled &&
            worldFrozen
        )
        {
            ResumeWorld();
        }
    }
}