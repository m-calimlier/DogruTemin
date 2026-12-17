using DogruTemin.Core.Modules.Records;

namespace DogruTemin.Core.Modules.Archive;

public sealed record ArchiveSummary(RecordSummary Record, bool IsActive, int ProductCount, int FirmCount,
    decimal FinalTotal, DateTime LastSavedAt);

public sealed record ArchiveListing(IReadOnlyList<ArchiveSummary> Records, IReadOnlyList<string> Warnings);

/// <summary>Builds archive read models without referencing a window or WPF controls.</summary>
public sealed class ArchiveQueryService(IProcurementRecordStore records)
{
    public ArchiveListing Read(string? activeRecordId)
    {
        var rows = records.ListRecordSummaries().Select(data => new ArchiveSummary(data,
            !string.IsNullOrWhiteSpace(activeRecordId) && data.RecordId == activeRecordId,
            data.ProductCount, data.FirmCount, data.FinalTotal, data.LastSavedAt)).ToArray();
        return new ArchiveListing(rows, records.LastArchiveWarnings.ToArray());
    }
}
