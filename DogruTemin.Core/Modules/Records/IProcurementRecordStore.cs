using DogruTemin.Core.Models;

namespace DogruTemin.Core.Modules.Records;

/// <summary>Record operations used by application workflows; no filesystem or UI types.</summary>
public interface IProcurementRecordStore
{
    string? LastBackupWarning { get; }
    IReadOnlyList<string> LastArchiveWarnings { get; }
    IReadOnlyList<ProcurementData> ListRecords();
    IReadOnlyList<RecordSummary> ListRecordSummaries() => ListRecords().Select(RecordSummary.From).ToArray();
    ProcurementData? LoadRecord(string recordId, out string? warning);
    void Save(ProcurementData data, bool createBackup = true);
    void SaveDraft(ProcurementData data, bool createBackup);
    void ActivateRecord(ProcurementData data);
    void ClearActiveFile();
    bool DeleteRecord(string recordId);
    ProcurementData? RestoreMostRecentlyDeleted(out string? warning);
}
