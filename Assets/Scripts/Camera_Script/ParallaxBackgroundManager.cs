using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public class ParallaxBackgroundManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Transform player;
    [Tooltip("Vide = detection automatique des zones actives dans la scene au demarrage.")]
    [SerializeField] private ParallaxBackgroundZone[] screens;

    [Header("Zone Selection")]
    [Tooltip("Si active, aucun background automatique hors des zones. Sinon, utilise la zone la plus proche.")]
    [SerializeField] private bool onlyInsideZones = false;

    [Header("Transitions")]
    [Min(0f)] [SerializeField] private float transitionDuration = 0.45f;
    [Tooltip("Lissage du fond uniquement. 0 si la camera est deja suffisamment fluide.")]
    [Min(0f)] [SerializeField] private float cameraSmoothing = 0.12f;

    private readonly List<ParallaxBackgroundZone> zones = new List<ParallaxBackgroundZone>();
    private float[] weights;
    private Vector2 smoothCameraPosition;
    private Vector2 smoothVelocity;
    private ParallaxBackgroundZone manualScreen;
    private bool initialized;

    private void Start()
    {
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogWarning("Parallax: aucune camera assignee.", this);
            enabled = false;
            return;
        }

        if (screens == null || screens.Length == 0)
            screens = FindObjectsByType<ParallaxBackgroundZone>(FindObjectsSortMode.None);

        foreach (ParallaxBackgroundZone screen in screens)
        {
            if (screen == null || zones.Contains(screen)) continue;
            zones.Add(screen);
            screen.Initialize(zones.Count - 1);
        }

        if (zones.Count == 0)
        {
            Debug.LogWarning("Parallax: aucune zone de background trouvee.", this);
            return;
        }

        weights = new float[zones.Count];
        smoothCameraPosition = targetCamera.transform.position;
        initialized = true;
        UpdateBackgrounds(true);
    }

    private void LateUpdate()
    {
        if (initialized && targetCamera != null) UpdateBackgrounds(false);
    }

    private void UpdateBackgrounds(bool instant)
    {
        Vector2 cameraPosition = targetCamera.transform.position;
        float cameraHalfWidth = targetCamera.orthographicSize * targetCamera.aspect;
        if (instant || cameraSmoothing <= 0f)
        {
            smoothCameraPosition = cameraPosition;
            smoothVelocity = Vector2.zero;
        }
        else if (Time.deltaTime > 0f)
        {
            smoothCameraPosition = Vector2.SmoothDamp(smoothCameraPosition, cameraPosition,
                ref smoothVelocity, cameraSmoothing, Mathf.Infinity, Time.deltaTime);
        }

        ParallaxBackgroundZone selected = manualScreen != null && manualScreen.isActiveAndEnabled
            && zones.Contains(manualScreen) ? manualScreen : FindScreen(cameraPosition);

        float step = instant || transitionDuration <= 0f ? 1f : Time.deltaTime / transitionDuration;
        Vector2 playerPosition = player != null ? (Vector2)player.position : cameraPosition;

        for (int i = 0; i < zones.Count; i++)
        {
            ParallaxBackgroundZone zone = zones[i];
            if (zone == null || !zone.isActiveAndEnabled)
            {
                weights[i] = 0f;
                if (zone != null) zone.SetOpacity(0f);
                continue;
            }

            float targetWeight = zone == selected ? 1f : 0f;
            weights[i] = Mathf.MoveTowards(weights[i], targetWeight, step);
        }

        // Le poids restant represente le decor normal de la scene.
        // Il permet un vrai fondu vers/depuis une absence de background.
        float totalWeight = 0f;
        for (int i = 0; i < zones.Count; i++) totalWeight += weights[i];
        float totalBelow = Mathf.Max(0f, 1f - totalWeight);

        for (int i = 0; i < zones.Count; i++)
        {
            ParallaxBackgroundZone zone = zones[i];
            if (zone == null || !zone.isActiveAndEnabled) continue;
            totalBelow += weights[i];

            if (weights[i] > 0f)
                zone.UpdateParallax(cameraPosition, smoothCameraPosition, playerPosition, player != null, cameraHalfWidth);

            // Alpha compositing: le fond visible le plus bas reste opaque si son art l'est.
            // Evite le trou sombre d'un fondu 50/50 entre deux fonds opaques.
            float opacity = totalBelow > 0f ? weights[i] / totalBelow : 0f;
            zone.SetOpacity(opacity);
        }
    }

    private ParallaxBackgroundZone FindScreen(Vector2 cameraPosition)
    {
        ParallaxBackgroundZone best = null;
        float bestArea = float.PositiveInfinity;
        float bestCenter = float.PositiveInfinity;

        foreach (ParallaxBackgroundZone zone in zones)
        {
            if (zone == null || !zone.isActiveAndEnabled) continue;
            float area = zone.DistanceToAreaSquared(cameraPosition);
            float center = ((Vector2)zone.transform.position - cameraPosition).sqrMagnitude;

            bool better = best == null || area < bestArea;
            if (best != null && Mathf.Approximately(area, bestArea))
            {
                if (zone.Priority != best.Priority && area == 0f && bestArea == 0f)
                    better = zone.Priority > best.Priority;
                else
                    better = center < bestCenter;
            }

            if (better)
            {
                best = zone;
                bestArea = area;
                bestCenter = center;
            }
        }
        if (onlyInsideZones && bestArea > 0f) return null;
        return best;
    }

    // Optionnel: un controleur de camera peut choisir explicitement son ecran.
    public void SetActiveScreen(ParallaxBackgroundZone screen)
    {
        if (screen != null && initialized && !zones.Contains(screen))
        {
            Debug.LogWarning("Parallax: cette zone ne fait pas partie du manager.", this);
            return;
        }
        manualScreen = screen;
    }

    public void UseAutomaticSelection()
    {
        manualScreen = null;
    }
}
