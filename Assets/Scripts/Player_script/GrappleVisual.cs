using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public class GrappleVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LineRenderer sourceLineRenderer;
    [SerializeField] private SpriteRenderer ropeRenderer;
    [SerializeField] private SpriteRenderer anchorRenderer;
    [Header("Visual Settings")]
    [SerializeField] private bool hideOriginalLine = true;
    [SerializeField, Min(0.001f)] private float ropeThickness = 0.08f;
    [SerializeField] private float anchorRotationOffset = 0f;
    [SerializeField] private float anchorPositionOffset = 0f;
    [SerializeField] private int ropeSortingOrder = 5;
    [SerializeField] private int anchorSortingOrder = 6;

    private LineRenderer hiddenLine;
    private bool previousForceRenderingOff;

    private void OnEnable()
    {
        SetVisible(false);
    }

    private void LateUpdate()
    {
        if (hiddenLine != null && (hiddenLine != sourceLineRenderer || !hideOriginalLine))
            RestoreLine();

        if (sourceLineRenderer == null || ropeRenderer == null || anchorRenderer == null ||
            ropeRenderer == anchorRenderer || ropeRenderer.sprite == null || anchorRenderer.sprite == null)
        {
            RestoreLine();
            SetVisible(false);
            return;
        }

        if (hideOriginalLine)
        {
            if (hiddenLine == null)
            {
                hiddenLine = sourceLineRenderer;
                previousForceRenderingOff = hiddenLine.forceRenderingOff;
            }
            hiddenLine.forceRenderingOff = true;
        }

        if (!sourceLineRenderer.enabled || !sourceLineRenderer.gameObject.activeInHierarchy ||
            sourceLineRenderer.positionCount < 2)
        {
            SetVisible(false);
            return;
        }

        Vector3 start = sourceLineRenderer.GetPosition(0);
        Vector3 end = sourceLineRenderer.GetPosition(sourceLineRenderer.positionCount - 1);
        if (!sourceLineRenderer.useWorldSpace)
        {
            start = sourceLineRenderer.transform.TransformPoint(start);
            end = sourceLineRenderer.transform.TransformPoint(end);
        }
        Vector2 delta = (Vector2)(end - start);
        float length = delta.magnitude;
        if (length < 0.0001f)
        {
            SetVisible(false);
            return;
        }

        Vector2 direction = delta / length;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Transform rope = ropeRenderer.transform;
        rope.SetPositionAndRotation((start + end) * 0.5f, Quaternion.Euler(0f, 0f, angle));
        ropeRenderer.drawMode = SpriteDrawMode.Tiled;
        ropeRenderer.tileMode = SpriteTileMode.Continuous;
        Vector3 scale = rope.lossyScale;
        ropeRenderer.size = new Vector2(length / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            ropeThickness / Mathf.Max(0.0001f, Mathf.Abs(scale.y)));
        anchorRenderer.transform.SetPositionAndRotation(end + (Vector3)(direction * anchorPositionOffset),
            Quaternion.Euler(0f, 0f, angle + anchorRotationOffset));
        ropeRenderer.sortingOrder = ropeSortingOrder;
        anchorRenderer.sortingOrder = anchorSortingOrder;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (ropeRenderer != null) ropeRenderer.enabled = visible;
        if (anchorRenderer != null) anchorRenderer.enabled = visible;
    }

    private void RestoreLine()
    {
        if (hiddenLine != null) hiddenLine.forceRenderingOff = previousForceRenderingOff;
        hiddenLine = null;
    }

    private void OnDisable()
    {
        RestoreLine();
        SetVisible(false);
    }
}
