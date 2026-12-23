using TMPro;
using UnityEngine;

public class SaveSlotsMenu : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameplaySceneName;
    [Header("Save Slots")]
    [SerializeField] private SaveSlotView slot1;
    [SerializeField] private SaveSlotView slot2;
    [Header("Delete UI")]
    [SerializeField] private TMP_Text deleteButtonText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private GameObject confirmationPanel;
    [SerializeField] private TMP_Text confirmationText;

    private bool deleteMode;
    private int pendingDelete;
    private bool loading;

    private void OnEnable()
    {
        loading = false;
        CancelDelete();
        RefreshSlots();
    }

    public void SelectSlot1() { SelectSlot(1); }
    public void SelectSlot2() { SelectSlot(2); }

    private void SelectSlot(int slot)
    {
        if (loading || pendingDelete != 0) return;
        if (!deleteMode)
        {
            loading = true;
            if (!SaveSlotManager.StartSlot(slot, gameplaySceneName)) loading = false;
            return;
        }
        if (!SaveSlotManager.SlotExists(slot))
        {
            if (instructionText != null) instructionText.text = "This save is already empty.";
            return;
        }
        if (confirmationPanel == null)
        {
            Debug.LogError("SaveSlotsMenu: assign a confirmation panel before deleting a save.");
            return;
        }
        pendingDelete = slot;
        if (confirmationText != null) confirmationText.text = "Delete Save 0" + slot + "?";
        confirmationPanel.SetActive(true);
    }

    public void ToggleDeleteMode()
    {
        if (loading) return;
        if (deleteMode) { CancelDelete(); return; }
        deleteMode = true;
        if (deleteButtonText != null) deleteButtonText.text = "Cancel";
        if (instructionText != null) instructionText.text = "Select a save to delete.";
    }

    public void ConfirmDelete()
    {
        if (!deleteMode || pendingDelete == 0) return;
        bool deleted = SaveSlotManager.DeleteSlot(pendingDelete);
        CancelDelete();
        RefreshSlots();
        if (instructionText != null) instructionText.text = deleted ? "Save deleted." : "Unable to delete save.";
    }

    public void CancelDelete()
    {
        deleteMode = false;
        pendingDelete = 0;
        if (confirmationPanel != null) confirmationPanel.SetActive(false);
        if (deleteButtonText != null) deleteButtonText.text = "Delete";
        if (instructionText != null) instructionText.text = "";
    }

    public void RefreshSlots()
    {
        if (slot1 != null) slot1.Refresh(1);
        if (slot2 != null) slot2.Refresh(2);
    }
}
