using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotView : MonoBehaviour
{
    [Serializable]
    private class TrophyIcon
    {
        public Image image;
        public Sprite graySprite;
        public Sprite collectedSprite;
    }

    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField, Min(1)] private int minimumCoinDigits = 3;
    [SerializeField] private TrophyIcon[] trophyIcons = new TrophyIcon[3];

    public void Refresh(int slot)
    {
        SaveSlotData data = SaveSlotManager.ReadSlot(slot);
        if (coinsText != null) coinsText.text = data.coins.ToString("D" + Mathf.Clamp(minimumCoinDigits, 1, 20));
        if (timeText != null) timeText.text = FormatTime(data.playTimeSeconds);
        if (statusText != null) statusText.text = SaveSlotManager.SlotExists(slot) ? "Continue" : "New Game";
        for (int i = 0; i < 3 && trophyIcons != null && i < trophyIcons.Length; i++)
        {
            TrophyIcon icon = trophyIcons[i];
            if (icon == null || icon.image == null) continue;
            icon.image.sprite = data.HasTrophy(i + 1) ? icon.collectedSprite : icon.graySprite;
        }
    }

    private static string FormatTime(double seconds)
    {
        long total = (long)Math.Min(Math.Floor(Math.Max(0, seconds)), 315537897599d);
        return (total / 3600).ToString("D2") + ":" + ((total / 60) % 60).ToString("D2") + ":" + (total % 60).ToString("D2");
    }
}
