
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class SaveSlotData
{
    public int coins;
    public double playTimeSeconds;
    public int trophyMask;

    public bool HasTrophy(int id)
    {
        return id >= 1 && id <= 3 && (trophyMask & (1 << (id - 1))) != 0;
    }
}

// Created automatically by the menu; do not add to either scene.
[DisallowMultipleComponent]
public class SaveSlotManager : MonoBehaviour
{
    private const float AutosaveInterval = 30f;
    private const string KeyPrefix = "Game.SaveSlot.";
    private static SaveSlotManager instance;
    private int activeSlot;
    private string gameplayScene;
    private SaveSlotData data;
    private double elapsedSinceSave;
    private bool wasPaused;
    private bool menuPaused;

    public static bool HasActiveSlot => instance != null && instance.activeSlot != 0 && instance.data != null;
    public static int CurrentCoins => HasActiveSlot ? instance.data.coins : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    private static bool IsValidSlot(int slot) { return slot == 1 || slot == 2; }
    private static string Key(int slot) { return KeyPrefix + slot; }

    public static bool SlotExists(int slot)
    {
        return IsValidSlot(slot) && PlayerPrefs.HasKey(Key(slot));
    }

    public static SaveSlotData ReadSlot(int slot)
    {
        if (!SlotExists(slot)) return new SaveSlotData();
        try
        {
            SaveSlotData result = JsonUtility.FromJson<SaveSlotData>(PlayerPrefs.GetString(Key(slot)));
            if (result == null) return new SaveSlotData();
            result.coins = Mathf.Max(0, result.coins);
            if (double.IsNaN(result.playTimeSeconds) || double.IsInfinity(result.playTimeSeconds) || result.playTimeSeconds < 0)
                result.playTimeSeconds = 0;
            result.trophyMask &= 7;
            return result;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Save slot " + slot + " could not be read: " + exception.Message);
            return new SaveSlotData();
        }
    }

    public static bool StartSlot(int slot, string sceneName)
    {
        if (ScenePixelTransition.InputLocked) return false;

        if (!IsValidSlot(slot) || string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Save slots: invalid slot or gameplay scene. Check the Build Profiles scene list.");
            return false;
        }
        if (instance == null)
            instance = new GameObject("SaveSlotManager").AddComponent<SaveSlotManager>();
        SaveNow();
        instance.activeSlot = slot;
        instance.gameplayScene = sceneName;
        instance.data = ReadSlot(slot);
        instance.elapsedSinceSave = 0;
        instance.wasPaused = false;
        instance.menuPaused = false;
        SaveNow(); // Create the slot before PlayerCoins.Awake in the gameplay scene.

        return ScenePixelTransition.LoadSceneWithTransition(sceneName);
    }

    public static bool DeleteSlot(int slot)
    {
        if (!IsValidSlot(slot) || (HasActiveSlot && instance.activeSlot == slot)) return false;
        PlayerPrefs.DeleteKey(Key(slot));
        PlayerPrefs.Save();
        return true;
    }

    public static void SetCoins(int amount)
    {
        if (HasActiveSlot) instance.data.coins = Mathf.Max(0, amount);
    }

    public static bool RegisterTrophy(int id)
    {
        if (!HasActiveSlot || id < 1 || id > 3) return false;
        bool newTrophy = !instance.data.HasTrophy(id);
        instance.data.trophyMask |= 1 << (id - 1);
        return newTrophy;
    }

    public static void SaveNow()
    {
        if (!HasActiveSlot) return;
        PlayerPrefs.SetString(Key(instance.activeSlot), JsonUtility.ToJson(instance.data));
        PlayerPrefs.Save();
        instance.elapsedSinceSave = 0;
    }

    // Optional explicit hook for an existing pause menu's opening method.
    public static void NotifyPauseOpened() { SaveNow(); }

    // For pause menus that do not set Time.timeScale to zero.
    public static void SetMenuPaused(bool paused)
    {
        if (!HasActiveSlot) return;
        if (paused && !instance.menuPaused) SaveNow();
        instance.menuPaused = paused;
        if (paused) instance.wasPaused = true;
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void LateUpdate()
    {
        if (!HasActiveSlot || SceneManager.GetActiveScene().name != gameplayScene) return;
        if (ScenePixelTransition.InputLocked) return;
        bool paused = menuPaused || Time.timeScale <= 0f;
        if (paused)
        {
            if (!wasPaused) SaveNow();
            wasPaused = true;
            return;
        }
        if (wasPaused)
        {
            wasPaused = false;
            return; // Do not count the frame spanning the pause/resume transition.
        }
        double dt = Time.unscaledDeltaTime;
        data.playTimeSeconds += dt;
        elapsedSinceSave += dt;
        if (elapsedSinceSave >= AutosaveInterval) SaveNow();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (!HasActiveSlot) return;
        if (previous.name == gameplayScene)
        {
            SaveNow();
            menuPaused = false;
            wasPaused = false;
        }
        if (next.name != gameplayScene)
        {
            activeSlot = 0;
            data = null;
            elapsedSinceSave = 0;
            wasPaused = false;
        }
    }

    private void OnApplicationQuit() { SaveNow(); }
    private void OnApplicationPause(bool paused) { if (paused) SaveNow(); }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        instance = null;
    }
}
