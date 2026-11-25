using System.Collections.Generic;
using UnityEngine;

public class GrappleSpeedTrail : MonoBehaviour
{
    // =====================================================
    // REFERENCES
    // =====================================================

    [Header("References")]

    [Tooltip(
        "Racine contenant uniquement les SpriteRenderer visuels du joueur."
    )]
    [SerializeField]
    private Transform visualRoot;

    [Tooltip(
        "La vraie Grapple Line du Player, PAS la Preview Line."
    )]
    [SerializeField]
    private LineRenderer grappleLine;

    [Tooltip(
        "Material utilisant le shader Custom/WhiteSpeedAfterimage. " +
        "Peut être laissé vide : le script tentera de le créer automatiquement."
    )]
    [SerializeField]
    private Material afterimageMaterial;


    // =====================================================
    // TRAIL SPAWN
    // =====================================================

    [Header("Trail Spawn")]

    [Tooltip(
        "Vitesse minimale du Player pour commencer à créer la traînée."
    )]
    [SerializeField]
    private float minimumTrailSpeed = 3f;

    [Tooltip(
        "Temps entre chaque copie blanche."
    )]
    [SerializeField]
    private float spawnInterval = 0.035f;

    [Tooltip(
        "Nombre maximum de copies pouvant être créées dans une seule frame."
    )]
    [SerializeField]
    private int maxSpawnsPerFrame = 3;


    // =====================================================
    // GHOST
    // =====================================================

    [Header("Afterimage")]

    [Tooltip(
        "Durée de vie d'une copie."
    )]
    [SerializeField]
    private float ghostLifetime = 0.20f;

    [Tooltip(
        "Nombre de bandes horizontales utilisées pour la désintégration."
    )]
    [SerializeField]
    [Range(2, 30)]
    private int horizontalSlices = 10;

    [Tooltip(
        "Épaisseur finale des traits horizontaux."
    )]
    [SerializeField]
    [Range(0.01f, 0.45f)]
    private float finalLineThickness = 0.08f;

    [Tooltip(
        "Étirement horizontal de la copie pendant sa disparition."
    )]
    [SerializeField]
    private float horizontalStretch = 1.35f;

    [Tooltip(
        "Petit déplacement de la copie dans la direction opposée au dash."
    )]
    [SerializeField]
    private float backwardDriftSpeed = 0.5f;


    // =====================================================
    // SORTING
    // =====================================================

    [Header("Sorting")]

    [Tooltip(
        "Décalage du Sorting Order des copies. " +
        "1 signifie qu'elles sont juste derrière le joueur."
    )]
    [SerializeField]
    private int sortingOrderBehindPlayer = 1;


    // =====================================================
    // PRIVATE
    // =====================================================

    private SpriteRenderer[] sourceRenderers;

    private Vector3 previousPosition;

    private float spawnTimer;

    private Material runtimeMaterial;

    private bool createdRuntimeMaterial;


    // =====================================================
    // UNITY
    // =====================================================

    private void Awake()
    {
        if (visualRoot == null)
        {
            visualRoot = transform;
        }


        sourceRenderers =
            visualRoot.GetComponentsInChildren<SpriteRenderer>(
                true
            );


        PrepareMaterial();


        previousPosition =
            transform.position;
    }


    private void OnEnable()
    {
        previousPosition =
            transform.position;

        spawnTimer =
            0f;
    }


    private void LateUpdate()
    {
        Vector3 currentPosition =
            transform.position;


        Vector3 movement =
            currentPosition -
            previousPosition;


        float deltaTime =
            Time.deltaTime;


        float currentSpeed =
            0f;


        if (deltaTime > 0f)
        {
            currentSpeed =
                movement.magnitude /
                deltaTime;
        }


        bool grappleActive =
            grappleLine != null &&
            grappleLine.enabled;


        bool playerMovingFastEnough =
            currentSpeed >=
            minimumTrailSpeed;


        bool shouldCreateTrail =
            grappleActive &&
            playerMovingFastEnough &&
            runtimeMaterial != null;


        if (shouldCreateTrail)
        {
            spawnTimer +=
                deltaTime;


            int spawnedThisFrame =
                0;


            while (
                spawnTimer >=
                    spawnInterval &&
                spawnedThisFrame <
                    maxSpawnsPerFrame
            )
            {
                spawnTimer -=
                    spawnInterval;


                Vector3 movementDirection =
                    movement.sqrMagnitude >
                    0.0001f
                        ? movement.normalized
                        : Vector3.zero;


                CreateAfterimage(
                    movementDirection
                );


                spawnedThisFrame++;
            }
        }
        else
        {
            /*
             * Dès que le dash s'arrête,
             * on remet le timer à zéro.
             *
             * Ainsi on ne crée pas une copie
             * instantanément au prochain dash.
             */
            spawnTimer =
                0f;
        }


        previousPosition =
            currentPosition;
    }


    private void OnDestroy()
    {
        if (
            createdRuntimeMaterial &&
            runtimeMaterial != null
        )
        {
            Destroy(
                runtimeMaterial
            );
        }
    }


    // =====================================================
    // MATERIAL
    // =====================================================

    private void PrepareMaterial()
    {
        if (afterimageMaterial != null)
        {
            runtimeMaterial =
                afterimageMaterial;

            return;
        }


        Shader shader =
            Shader.Find(
                "Custom/WhiteSpeedAfterimage"
            );


        if (shader == null)
        {
            Debug.LogWarning(
                "GrappleSpeedTrail : shader " +
                "'Custom/WhiteSpeedAfterimage' introuvable.",
                this
            );

            return;
        }


        runtimeMaterial =
            new Material(
                shader
            );


        runtimeMaterial.name =
            "Runtime White Speed Afterimage";


        createdRuntimeMaterial =
            true;
    }


    // =====================================================
    // CREATE GHOST
    // =====================================================

    private void CreateAfterimage(
        Vector3 movementDirection
    )
    {
        if (
            sourceRenderers == null ||
            sourceRenderers.Length == 0
        )
        {
            return;
        }


        GameObject ghostRoot =
            new GameObject(
                "Grapple Speed Afterimage"
            );


        ghostRoot.transform.position =
            transform.position;


        List<SpriteRenderer> ghostRenderers =
            new List<SpriteRenderer>();


        foreach (
            SpriteRenderer source
            in sourceRenderers
        )
        {
            if (source == null)
            {
                continue;
            }


            if (!source.enabled)
            {
                continue;
            }


            if (source.sprite == null)
            {
                continue;
            }


            CreateGhostPart(
                source,
                ghostRoot.transform,
                ghostRenderers
            );
        }


        if (ghostRenderers.Count == 0)
        {
            Destroy(
                ghostRoot
            );

            return;
        }


        GrappleSpeedAfterimageGhost ghost =
            ghostRoot.AddComponent
                <GrappleSpeedAfterimageGhost>();


        ghost.Initialize(
            ghostRenderers.ToArray(),
            ghostLifetime,
            horizontalSlices,
            finalLineThickness,
            horizontalStretch,
            -movementDirection,
            backwardDriftSpeed
        );
    }


    // =====================================================
    // CREATE ONE SPRITE PART
    // =====================================================

    private void CreateGhostPart(
        SpriteRenderer source,
        Transform ghostRoot,
        List<SpriteRenderer> result
    )
    {
        GameObject part =
            new GameObject(
                source.gameObject.name +
                " Ghost"
            );


        Transform partTransform =
            part.transform;


        partTransform.SetParent(
            ghostRoot,
            false
        );


        /*
         * On copie exactement la position actuelle
         * du SpriteRenderer du joueur.
         */
        partTransform.position =
            source.transform.position;


        partTransform.rotation =
            source.transform.rotation;


        /*
         * Le parent Ghost a une scale de 1,
         * donc on peut reprendre la scale monde.
         */
        partTransform.localScale =
            source.transform.lossyScale;


        SpriteRenderer ghostRenderer =
            part.AddComponent<SpriteRenderer>();


        ghostRenderer.sprite =
            source.sprite;


        ghostRenderer.flipX =
            source.flipX;


        ghostRenderer.flipY =
            source.flipY;


        ghostRenderer.drawMode =
            source.drawMode;


        if (
            source.drawMode !=
            SpriteDrawMode.Simple
        )
        {
            ghostRenderer.size =
                source.size;
        }


        ghostRenderer.maskInteraction =
            source.maskInteraction;


        ghostRenderer.spriteSortPoint =
            source.spriteSortPoint;


        ghostRenderer.sortingLayerID =
            source.sortingLayerID;


        ghostRenderer.sortingOrder =
            source.sortingOrder -
            sortingOrderBehindPlayer;


        ghostRenderer.sharedMaterial =
            runtimeMaterial;


        /*
         * Le shader utilise l'alpha du Sprite
         * mais ignore complètement ses couleurs.
         */
        ghostRenderer.color =
            Color.white;


        result.Add(
            ghostRenderer
        );
    }


    // =====================================================
    // VALIDATION
    // =====================================================

    private void OnValidate()
    {
        minimumTrailSpeed =
            Mathf.Max(
                0f,
                minimumTrailSpeed
            );


        spawnInterval =
            Mathf.Max(
                0.005f,
                spawnInterval
            );


        maxSpawnsPerFrame =
            Mathf.Max(
                1,
                maxSpawnsPerFrame
            );


        ghostLifetime =
            Mathf.Max(
                0.02f,
                ghostLifetime
            );


        horizontalSlices =
            Mathf.Clamp(
                horizontalSlices,
                2,
                30
            );


        finalLineThickness =
            Mathf.Clamp(
                finalLineThickness,
                0.01f,
                0.45f
            );


        horizontalStretch =
            Mathf.Max(
                1f,
                horizontalStretch
            );


        backwardDriftSpeed =
            Mathf.Max(
                0f,
                backwardDriftSpeed
            );


        sortingOrderBehindPlayer =
            Mathf.Max(
                0,
                sortingOrderBehindPlayer
            );
    }
}


// =========================================================
// AFTERIMAGE GHOST
// =========================================================

public class GrappleSpeedAfterimageGhost :
    MonoBehaviour
{
    // =====================================================
    // SHADER PROPERTIES
    // =====================================================

    private static readonly int CutProgressID =
        Shader.PropertyToID(
            "_CutProgress"
        );


    private static readonly int StripeCountID =
        Shader.PropertyToID(
            "_StripeCount"
        );


    private static readonly int LineThicknessID =
        Shader.PropertyToID(
            "_LineThickness"
        );


    private static readonly int GhostAlphaID =
        Shader.PropertyToID(
            "_GhostAlpha"
        );


    // =====================================================
    // PRIVATE
    // =====================================================

    private SpriteRenderer[] renderers;

    private Vector3[] originalScales;

    private MaterialPropertyBlock propertyBlock;


    private float lifetime;

    private float age;


    private float stripeCount;

    private float lineThickness;

    private float horizontalStretch;


    private Vector3 driftDirection;

    private float driftSpeed;


    // =====================================================
    // INITIALIZE
    // =====================================================

    public void Initialize(
        SpriteRenderer[] ghostRenderers,
        float ghostLifetime,
        int horizontalSlices,
        float finalThickness,
        float stretch,
        Vector3 backwardsDirection,
        float backwardsSpeed
    )
    {
        renderers =
            ghostRenderers;


        lifetime =
            Mathf.Max(
                0.02f,
                ghostLifetime
            );


        stripeCount =
            horizontalSlices;


        lineThickness =
            finalThickness;


        horizontalStretch =
            stretch;


        driftDirection =
            backwardsDirection;


        driftSpeed =
            backwardsSpeed;


        propertyBlock =
            new MaterialPropertyBlock();


        originalScales =
            new Vector3[
                renderers.Length
            ];


        for (
            int i = 0;
            i < renderers.Length;
            i++
        )
        {
            if (renderers[i] == null)
            {
                continue;
            }


            originalScales[i] =
                renderers[i]
                    .transform
                    .localScale;
        }


        UpdateVisuals(
            0f
        );
    }


    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        age +=
            Time.deltaTime;


        float progress =
            Mathf.Clamp01(
                age /
                lifetime
            );


        // =================================================
        // BACKWARD DRIFT
        // =================================================

        transform.position +=
            driftDirection *
            driftSpeed *
            Time.deltaTime;


        // =================================================
        // VISUAL
        // =================================================

        UpdateVisuals(
            progress
        );


        // =================================================
        // END
        // =================================================

        if (progress >= 1f)
        {
            Destroy(
                gameObject
            );
        }
    }


    // =====================================================
    // VISUAL UPDATE
    // =====================================================

    private void UpdateVisuals(
        float progress
    )
    {
        /*
         * La découpe commence très vite,
         * mais pas exactement à la première frame.
         *
         * Ça permet de voir brièvement une vraie
         * silhouette blanche du Player.
         */
        float cutProgress =
            Mathf.InverseLerp(
                0.08f,
                0.85f,
                progress
            );


        /*
         * La copie garde un peu de force visuelle
         * au début puis disparaît rapidement.
         */
        float alpha =
            1f -
            progress;


        alpha *=
            alpha;


        float stretch =
            Mathf.Lerp(
                1f,
                horizontalStretch,
                progress
            );


        for (
            int i = 0;
            i < renderers.Length;
            i++
        )
        {
            SpriteRenderer current =
                renderers[i];


            if (current == null)
            {
                continue;
            }


            // =============================================
            // HORIZONTAL STRETCH
            // =============================================

            Vector3 scale =
                originalScales[i];


            scale.x *=
                stretch;


            current.transform.localScale =
                scale;


            // =============================================
            // SHADER
            // =============================================

            current.GetPropertyBlock(
                propertyBlock
            );


            propertyBlock.SetFloat(
                CutProgressID,
                cutProgress
            );


            propertyBlock.SetFloat(
                StripeCountID,
                stripeCount
            );


            propertyBlock.SetFloat(
                LineThicknessID,
                lineThickness
            );


            propertyBlock.SetFloat(
                GhostAlphaID,
                alpha
            );


            current.SetPropertyBlock(
                propertyBlock
            );
        }
    }
}