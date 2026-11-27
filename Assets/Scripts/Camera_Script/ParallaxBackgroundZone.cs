using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(SortingGroup))]
public class ParallaxBackgroundZone : MonoBehaviour
{
    [Serializable]
    public class ParallaxLayer
    {
        [FormerlySerializedAs("root")]
        [Tooltip("Empty GameObject contenant tous les objets de cette couche : arbres, rochers, sprites, etc. Aucun SpriteRenderer requis sur le groupe.")]
        public Transform layerGroup;

        // Compatibilite avec les scripts utilisant l'ancien nom.
        public Transform root { get => layerGroup; set => layerGroup = value; }
        [Tooltip("0 = fixe a l'ecran, 1 = fixe dans le monde. X et Y independants.")]
        public Vector2 factor = new Vector2(0.2f, 0.1f);
        [Tooltip("Limite du decalage visuel par axe, en unites Unity. 0 = illimite.")]
        public Vector2 maxOffset = Vector2.zero;
        [Tooltip("Repete automatiquement cette couche sur toute la largeur de la camera.")]
        public bool infiniteRepeatX = false;
        [Tooltip("Largeur du groupe complet en unites monde, espaces compris. 0 = limites des sprites calculees automatiquement si Infinite Repeat X est actif.")]
        [Min(0f)] public float repeatWidthX = 0f;
        [NonSerialized] public Vector3 originalOffset;
    }

    [Header("Screen / Zone")]
    [SerializeField] private Vector2 activationSize = new Vector2(18f, 10f);
    [SerializeField] private int priority = 0;
    [Tooltip("Position de reference de la camera pour laquelle les couches conservent leur placement dans la Scene. Vide = centre de la zone.")]
    [SerializeField] private Transform parallaxReference;
    [Tooltip("0 = camera uniquement. Augmenter pour du parallax avec une camera fixe.")]
    [Range(0f, 1f)] [SerializeField] private float playerInfluence = 0f;

    [Header("Background Layers")]
    [SerializeField] private ParallaxLayer[] layers = Array.Empty<ParallaxLayer>();

    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private bool[] originalEnabled;
    private float lastOpacity = -1f;
    private bool initialized;
    private Vector3 referencePosition;

    private sealed class RepeatTile
    {
        public SpriteRenderer[] copies;
    }

    private sealed class RepeatState
    {
        public SpriteRenderer[] sources;
        public float width;
        public float centerOffset;
        public int activeRadius;
        public readonly List<RepeatTile> tiles = new List<RepeatTile>();
    }

    private readonly Dictionary<ParallaxLayer, RepeatState> repeatStates =
        new Dictionary<ParallaxLayer, RepeatState>();

    public int Priority => priority;

    public float DistanceToAreaSquared(Vector2 point)
    {
        Vector2 delta = point - (Vector2)transform.position;
        float x = Mathf.Max(0f, Mathf.Abs(delta.x) - Mathf.Max(0f, activationSize.x) * 0.5f);
        float y = Mathf.Max(0f, Mathf.Abs(delta.y) - Mathf.Max(0f, activationSize.y) * 0.5f);
        return x * x + y * y;
    }

    public void Initialize(int sortingOrder)
    {
        GetComponent<SortingGroup>().sortingOrder = sortingOrder;
        if (initialized) return;
        initialized = true;
        referencePosition = parallaxReference != null ? parallaxReference.position : transform.position;
        if (layers == null) layers = Array.Empty<ParallaxLayer>();

        foreach (ParallaxLayer layer in layers)
        {
            if (layer == null || layer.layerGroup == null || layer.layerGroup == transform) continue;
            layer.originalOffset = layer.layerGroup.position - referencePosition;
        }

        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[renderers.Length];
        originalEnabled = new bool[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].color;
            originalEnabled[i] = renderers[i].enabled;
        }

        foreach (ParallaxLayer layer in layers)
        {
            if (layer == null || !layer.infiniteRepeatX || layer.layerGroup == null ||
                layer.layerGroup == transform) continue;
            InitializeRepeat(layer);
        }
    }

    public void UpdateParallax(Vector2 cameraPosition, Vector2 smoothCameraPosition,
        Vector2 playerPosition, bool hasPlayer, float cameraHalfWidth = 0f)
    {
        if (!initialized) return;
        Vector2 anchor = referencePosition;
        Vector2 movement = smoothCameraPosition - anchor;

        if (hasPlayer)
        {
            // Limite l'effet du joueur a la taille de cette zone.
            Vector2 playerOffset = playerPosition - cameraPosition;
            playerOffset.x = Mathf.Clamp(playerOffset.x, -activationSize.x * 0.5f, activationSize.x * 0.5f);
            playerOffset.y = Mathf.Clamp(playerOffset.y, -activationSize.y * 0.5f, activationSize.y * 0.5f);
            movement += playerOffset * playerInfluence;
        }

        foreach (ParallaxLayer layer in layers)
        {
            if (layer == null || layer.layerGroup == null || layer.layerGroup == transform) continue;
            Vector2 offset = -Vector2.Scale(movement, layer.factor);

            bool repeat = repeatStates.TryGetValue(layer, out RepeatState state);
            if (!repeat && layer.maxOffset.x > 0f) offset.x = Mathf.Clamp(offset.x, -layer.maxOffset.x, layer.maxOffset.x);
            if (layer.maxOffset.y > 0f) offset.y = Mathf.Clamp(offset.y, -layer.maxOffset.y, layer.maxOffset.y);

            // Recentre le motif le plus proche de la camera. Les copies masquent le saut.
            if (repeat)
            {
                float center = layer.originalOffset.x + offset.x + state.centerOffset;
                offset.x += Mathf.Repeat(center + state.width * 0.5f, state.width)
                    - state.width * 0.5f - center;
            }
            // Ancien mode : la texture contient deja des motifs repetes.
            else if (layer.repeatWidthX > 0.001f)
            {
                float width = layer.repeatWidthX;
                offset.x = Mathf.Repeat(offset.x + width * 0.5f, width) - width * 0.5f;
            }

            layer.layerGroup.position = new Vector3(
                cameraPosition.x + layer.originalOffset.x + offset.x,
                cameraPosition.y + layer.originalOffset.y + offset.y,
                referencePosition.z + layer.originalOffset.z);

            if (repeat) EnsureRepeatCoverage(state, cameraHalfWidth);
        }
    }

    public void SetOpacity(float opacity)
    {
        if (!initialized) return;
        opacity = Mathf.Clamp01(opacity);
        if (lastOpacity == opacity) return;
        lastOpacity = opacity;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null) continue;
            Color color = originalColors[i];
            color.a *= opacity;
            renderer.color = color;
            renderer.enabled = originalEnabled[i] && opacity > 0f;
        }

        // Les copies suivent exactement l'opacite des sprites originaux.
        foreach (RepeatState state in repeatStates.Values)
        {
            foreach (RepeatTile tile in state.tiles)
            {
                for (int i = 0; i < tile.copies.Length; i++)
                {
                    if (tile.copies[i] == null || state.sources[i] == null) continue;
                    tile.copies[i].color = state.sources[i].color;
                    tile.copies[i].enabled = state.sources[i].enabled;
                }
            }
        }
    }

    private void InitializeRepeat(ParallaxLayer layer)
    {
        if (repeatStates.ContainsKey(layer)) return;
        if (!layer.layerGroup.IsChildOf(transform))
        {
            Debug.LogWarning("Parallax: une couche repetee doit etre enfant de sa zone.", this);
            return;
        }

        List<SpriteRenderer> sources = new List<SpriteRenderer>();
        Bounds bounds = default;
        foreach (SpriteRenderer source in layer.layerGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (source.sprite == null || !source.enabled || !source.gameObject.activeInHierarchy) continue;
            if (sources.Count == 0) bounds = source.bounds;
            else bounds.Encapsulate(source.bounds);
            sources.Add(source);
        }

        float width = layer.repeatWidthX > 0.001f ? layer.repeatWidthX : bounds.size.x;
        if (sources.Count == 0 || width <= 0.001f)
        {
            Debug.LogWarning("Parallax: aucun motif valide pour la repetition de " + layer.layerGroup.name, this);
            return;
        }

        repeatStates.Add(layer, new RepeatState
        {
            sources = sources.ToArray(),
            width = width,
            centerOffset = bounds.center.x - layer.layerGroup.position.x
        });
    }

    private void EnsureRepeatCoverage(RepeatState state, float cameraHalfWidth)
    {
        // Une paire de marge couvre les bords, meme lors du recentrage du motif.
        int radius = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0f, cameraHalfWidth) / state.width) + 1);
        if (radius == state.activeRadius) return;

        // Les paires sont creees seulement lorsque la largeur de vue l'exige.
        // Elles sont ensuite reutilisees, sans Instantiate/Destroy a chaque frame.
        for (int i = state.tiles.Count / 2 + 1; i <= radius; i++)
        {
            state.tiles.Add(CreateRepeatTile(state, -i));
            state.tiles.Add(CreateRepeatTile(state, i));
        }

        for (int i = 0; i < state.tiles.Count; i++)
        {
            bool visible = i < radius * 2;
            foreach (SpriteRenderer copy in state.tiles[i].copies)
                if (copy != null) copy.gameObject.SetActive(visible);
        }
        state.activeRadius = radius;
    }

    private RepeatTile CreateRepeatTile(RepeatState state, int index)
    {
        RepeatTile tile = new RepeatTile { copies = new SpriteRenderer[state.sources.Length] };
        Vector3 worldOffset = Vector3.right * (state.width * index);

        for (int i = 0; i < state.sources.Length; i++)
        {
            SpriteRenderer source = state.sources[i];
            if (source == null) continue;

            // Copie uniquement le visuel, pas les scripts, colliders ou Animator.
            GameObject obj = new GameObject(source.name + "_Repeat_" + index);
            obj.layer = source.gameObject.layer;
            obj.transform.SetParent(source.transform, false);
            obj.transform.localPosition = source.transform.InverseTransformVector(worldOffset);

            SpriteRenderer copy = obj.AddComponent<SpriteRenderer>();
            copy.sprite = source.sprite;
            copy.sharedMaterials = source.sharedMaterials;
            copy.color = source.color;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder;
            copy.maskInteraction = source.maskInteraction;
            copy.spriteSortPoint = source.spriteSortPoint;
            copy.drawMode = source.drawMode;
            copy.size = source.size;
            copy.tileMode = source.tileMode;
            copy.adaptiveModeThreshold = source.adaptiveModeThreshold;
            copy.enabled = source.enabled;
            tile.copies[i] = copy;
        }
        return tile;
    }

    // Ajoute les groupes enfants directs sans effacer les couches deja configurees.
    [ContextMenu("Add Layers From Direct Children")]
    private void AddLayersFromDirectChildren()
    {
        if (Application.isPlaying) return;
        List<ParallaxLayer> result = new List<ParallaxLayer>(layers ?? Array.Empty<ParallaxLayer>());
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "Add Parallax Layers");
#endif
        foreach (Transform child in transform)
        {
            if (child.GetComponentsInChildren<SpriteRenderer>(true).Length == 0) continue;
            // Evite les doublons et les groupes imbriques deja configures.
            if (result.Exists(layer => layer != null && layer.layerGroup != null &&
                (layer.layerGroup == child || layer.layerGroup.IsChildOf(child) || child.IsChildOf(layer.layerGroup)))) continue;
            result.Add(new ParallaxLayer { layerGroup = child });
        }
        layers = result.ToArray();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
#endif
    }

    private void OnValidate()
    {
        activationSize.x = Mathf.Max(0.01f, activationSize.x);
        activationSize.y = Mathf.Max(0.01f, activationSize.y);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(activationSize.x, activationSize.y, 0f));
        Gizmos.DrawWireSphere(transform.position, 0.15f);
        if (parallaxReference != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(parallaxReference.position, 0.25f);
            Gizmos.DrawLine(transform.position, parallaxReference.position);
        }
    }
}
