using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class CupPauseDisplay : MonoBehaviour
{
    [Header("Level Reference")]
    [SerializeField] private CupLevelTracker levelTracker;

    [Header("Cup Images (by number)")]
    [SerializeField] private Image cup1;
    [SerializeField] private Image cup2;
    [SerializeField] private Image cup3;

    [Header("Sprites")]
    [SerializeField] private Sprite uncollectedSprite;
    [SerializeField] private Sprite collectedSprite;

    private CupLevelTracker subscribedTracker;

    private void OnEnable()
    {
        if (levelTracker == null)
            levelTracker = FindFirstObjectByType<CupLevelTracker>();

        if (levelTracker != null)
        {
            subscribedTracker = levelTracker;
            subscribedTracker.CupCollected += OnCupCollected;
        }
        else
        {
            Debug.LogWarning("CupPauseDisplay: assign the level's CupLevelTracker.", this);
        }

        Refresh();
    }

    private void OnDisable()
    {
        if (subscribedTracker != null)
            subscribedTracker.CupCollected -= OnCupCollected;
        subscribedTracker = null;
    }

    private void OnCupCollected(int cupNumber)
    {
        Refresh();
    }

    public void Refresh()
    {
        RefreshImage(cup1, 1);
        RefreshImage(cup2, 2);
        RefreshImage(cup3, 3);
    }

    private void RefreshImage(Image image, int cupNumber)
    {
        if (image == null) return;
        bool isCollected = levelTracker != null && levelTracker.IsCollected(cupNumber);
        image.sprite = isCollected ? collectedSprite : uncollectedSprite;
    }
}
