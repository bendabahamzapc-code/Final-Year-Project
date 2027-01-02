using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class DemoSaveSelection : MonoBehaviour
{
    [Header("Gameplay Scene")]
    [SerializeField] private string gameplaySceneName;

    [Header("Secret Scene")]
    [SerializeField] private string secretSceneName;

    private const string DeathKeyPrefix =
        "Game.Demo.SecretDeaths.";

    private const string UnlockKeyPrefix =
        "Game.Demo.DeathCounterUnlocked.";

    private static int pendingSlot;
    private static int currentSlot;

    private static string selectedGameplayScene;
    private static string selectedSecretScene;

    public static int CurrentSlot =>
        SaveSlotManager.HasActiveSlot &&
        SceneManager.GetActiveScene().name ==
        selectedGameplayScene
            ? currentSlot
            : 0;

    public static bool IsInSecretScene =>
        !string.IsNullOrWhiteSpace(selectedSecretScene) &&
        SceneManager.GetActiveScene().name ==
        selectedSecretScene;

    public static int SecretSlot =>
        IsInSecretScene &&
        IsValidSlot(currentSlot) &&
        SaveSlotManager.SlotExists(currentSlot)
            ? currentSlot
            : 0;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        pendingSlot = 0;
        currentSlot = 0;

        selectedGameplayScene = null;
        selectedSecretScene = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static bool IsValidSlot(int slot)
    {
        return slot == 1 || slot == 2;
    }

    // =====================================================
    // SAVE SELECTION
    // =====================================================

    public void RememberSlot1()
    {
        RememberSlot(1);
    }

    public void RememberSlot2()
    {
        RememberSlot(2);
    }

    private void RememberSlot(int slot)
    {
        if (ScenePixelTransition.InputLocked)
            return;

        if (string.IsNullOrWhiteSpace(gameplaySceneName))
            return;

        // Une nouvelle sauvegarde ne doit jamais
        // recuperer les statistiques d'une ancienne.
        ClearStatsIfSlotMissing(slot);

        pendingSlot = slot;

        selectedGameplayScene =
            gameplaySceneName;

        selectedSecretScene =
            secretSceneName;
    }

    private static void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode
    )
    {
        if (mode != LoadSceneMode.Single)
            return;

        // Niveau principal.
        if (scene.name == selectedGameplayScene &&
            SaveSlotManager.HasActiveSlot)
        {
            if (IsValidSlot(pendingSlot))
            {
                currentSlot = pendingSlot;
            }

            pendingSlot = 0;

            return;
        }

        // Niveau secret.
        // Conserve la sauvegarde meme si
        // SaveSlotManager la desactive.
        if (!string.IsNullOrWhiteSpace(selectedSecretScene) &&
            scene.name == selectedSecretScene &&
            IsValidSlot(currentSlot) &&
            SaveSlotManager.SlotExists(currentSlot))
        {
            pendingSlot = 0;

            return;
        }

        // Retour au menu ou autre scene.
        pendingSlot = 0;
        currentSlot = 0;
    }

    // =====================================================
    // TROPHY VERIFICATION
    // =====================================================

    public static bool HasAllThreeCups()
    {
        int slot = CurrentSlot;

        if (!IsValidSlot(slot))
            return false;

        if (!SaveSlotManager.SlotExists(slot))
            return false;

        SaveSlotManager.SaveNow();

        SaveSlotData data =
            SaveSlotManager.ReadSlot(slot);

        if (data == null)
            return false;

        return
            data.HasTrophy(1) &&
            data.HasTrophy(2) &&
            data.HasTrophy(3);
    }

    // =====================================================
    // DEATH COUNTER KEYS
    // =====================================================

    private static string GetDeathKey(int slot)
    {
        return DeathKeyPrefix + slot;
    }

    private static string GetUnlockKey(int slot)
    {
        return UnlockKeyPrefix + slot;
    }

    // =====================================================
    // DEATH COUNTER
    // =====================================================

    public static int GetDeathCount(int slot)
    {
        if (!IsValidSlot(slot) ||
            !SaveSlotManager.SlotExists(slot))
        {
            return 0;
        }

        return Mathf.Max(
            0,
            PlayerPrefs.GetInt(
                GetDeathKey(slot),
                0
            )
        );
    }

    public static bool RegisterSecretDeath()
    {
        int slot = SecretSlot;

        if (!IsValidSlot(slot))
            return false;

        int currentDeaths =
            GetDeathCount(slot);

        if (currentDeaths < int.MaxValue)
        {
            currentDeaths++;
        }

        PlayerPrefs.SetInt(
            GetDeathKey(slot),
            currentDeaths
        );

        PlayerPrefs.Save();

        return true;
    }

    // =====================================================
    // UNLOCK DEATH COUNTER DISPLAY
    // =====================================================

    public static bool IsDeathCounterUnlocked(int slot)
    {
        if (!IsValidSlot(slot) ||
            !SaveSlotManager.SlotExists(slot))
        {
            return false;
        }

        return PlayerPrefs.GetInt(
            GetUnlockKey(slot),
            0
        ) == 1;
    }

    public static bool UnlockDeathCounter()
    {
        int slot = SecretSlot;

        if (!IsValidSlot(slot))
            return false;

        if (IsDeathCounterUnlocked(slot))
            return true;

        PlayerPrefs.SetInt(
            GetUnlockKey(slot),
            1
        );

        PlayerPrefs.Save();

        return true;
    }

    // =====================================================
    // SAVE DELETION
    // =====================================================

    public static void ClearStatsIfSlotMissing(int slot)
    {
        if (!IsValidSlot(slot))
            return;

        // Ne supprime jamais les donnees
        // d'une sauvegarde encore existante.
        if (SaveSlotManager.SlotExists(slot))
            return;

        bool hasDeathData =
            PlayerPrefs.HasKey(GetDeathKey(slot));

        bool hasUnlockData =
            PlayerPrefs.HasKey(GetUnlockKey(slot));

        if (!hasDeathData && !hasUnlockData)
            return;

        PlayerPrefs.DeleteKey(
            GetDeathKey(slot)
        );

        PlayerPrefs.DeleteKey(
            GetUnlockKey(slot)
        );

        PlayerPrefs.Save();
    }

    public void AfterSaveDeletion()
    {
        ClearStatsIfSlotMissing(1);
        ClearStatsIfSlotMissing(2);

        pendingSlot = 0;
    }
}