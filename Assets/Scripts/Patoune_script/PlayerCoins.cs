using System;
using UnityEngine;

public class PlayerCoins : MonoBehaviour
{
    [SerializeField, Min(0)] private int initialCoins = 0;
    private const string SaveKey = "PlayerCoins.Total";
    public int CurrentCoins { get; private set; }
    public event Action<int> OnCoinsChanged;

    private void Awake()
    {
        CurrentCoins = Mathf.Max(0, PlayerPrefs.GetInt(SaveKey, initialCoins));
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        CurrentCoins = (int)Math.Min(int.MaxValue, (long)CurrentCoins + amount);
        SaveAndNotify();
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || amount > CurrentCoins) return false;
        CurrentCoins -= amount;
        SaveAndNotify();
        return true;
    }

    private void SaveAndNotify()
    {
        PlayerPrefs.SetInt(SaveKey, CurrentCoins);
        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(CurrentCoins);
    }
}
