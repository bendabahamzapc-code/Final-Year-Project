using TMPro;
using UnityEngine;

public class CoinUI : MonoBehaviour
{
    [SerializeField] private PlayerCoins playerCoins;
    [SerializeField] private TMP_Text coinText;
    [SerializeField, Min(1)] private int minimumDigits = 1;

    private void OnEnable()
    {
        if (playerCoins != null)
        {
            playerCoins.OnCoinsChanged += Refresh;
            Refresh(playerCoins.CurrentCoins);
        }
    }

    private void Start()
    {
        if (playerCoins != null) Refresh(playerCoins.CurrentCoins);
    }

    private void OnDisable()
    {
        if (playerCoins != null) playerCoins.OnCoinsChanged -= Refresh;
    }

    private void Refresh(int amount)
    {
        if (coinText != null) coinText.text = amount.ToString("D" + minimumDigits);
    }
}
