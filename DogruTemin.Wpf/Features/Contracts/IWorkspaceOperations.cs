using DogruTemin.Core.Models;

namespace DogruTemin.Wpf.Features.Contracts;

internal interface IWorkspaceOperations
{
    bool HasActiveOperation { get; }
    bool HasUnsavedWork();
    bool ConfirmRecordSwitch();
    bool ConfirmUnsavedWork(string actionText, string title);
    bool TrySaveOperation(bool archive = false);
    bool TryArchiveOperation();
    ProcurementData BuildDataFromUi();
    void ApplyDataToUi(ProcurementData data);
    void InitializeBlankState(ApplicationSettings? settings = null);
    void MarkDirty();
    void UpdateDerivedState(ProcurementData? supplied = null);
    void UpdateHomeActivitySummary();
    void SetSavedStatus(DateTime? savedAt = null);
    void ShowSavedStatus();
    void ShowDirtyStatus(string text = "Kaydedilmedi");
    void RefreshSaveStatusVisual();
    void RefreshArchiveEditState();
}
