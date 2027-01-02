using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DemoSaveSlotDeathsUI : MonoBehaviour
{
    [Header("Save Slot")]
    [SerializeField, Range(1, 2)]
    private int slotNumber = 1;

    [Header("Death Counter UI")]
    [SerializeField] private Image skullImage;
    [SerializeField] private TMP_Text deathsText;

    [Header("Text Settings")]
    [SerializeField, Min(1)]
    private int minimumDigits = 3;

    [SerializeField]
    private string textPrefix = "";

    [Header("Refresh Settings")]
    [SerializeField, Min(0.05f)]
    private float refreshInterval = 0.1f;

    private float nextRefreshTime;

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
            return;

        Refresh();
    }

    // =====================================================
    // REFRESH DEATH COUNTER
    // =====================================================

    public void Refresh()
    {
        nextRefreshTime =
            Time.unscaledTime + refreshInterval;

        bool slotExists =
            SaveSlotManager.SlotExists(slotNumber);

        // Nettoie les statistiques si
        // la sauvegarde a ete supprimee.
        if (!slotExists)
        {
            DemoSaveSelection.ClearStatsIfSlotMissing(
                slotNumber
            );
        }

        bool shouldDisplay =
            slotExists &&
            DemoSaveSelection.IsDeathCounterUnlocked(
                slotNumber
            );

        // Masque le sprite tant que le coeur
        // immortel n'a pas ete recupere.
        if (skullImage != null)
        {
            skullImage.enabled =
                shouldDisplay;
        }

        if (deathsText == null)
            return;

        // Masque egalement le texte.
        deathsText.enabled =
            shouldDisplay;

        if (!shouldDisplay)
        {
            deathsText.text = "";
            return;
        }

        int deathCount =
            DemoSaveSelection.GetDeathCount(
                slotNumber
            );

        deathsText.text =
            textPrefix +
            deathCount.ToString(
                "D" + Mathf.Clamp(
                    minimumDigits,
                    1,
                    10
                )
            );
    }

    private void OnValidate()
    {
        slotNumber =
            Mathf.Clamp(slotNumber, 1, 2);

        minimumDigits =
            Mathf.Max(1, minimumDigits);

        refreshInterval =
            Mathf.Max(0.05f, refreshInterval);
    }
}