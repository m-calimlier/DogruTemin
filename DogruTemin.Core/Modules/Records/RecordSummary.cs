using System.Collections.ObjectModel;
using DogruTemin.Core.Models;
using DogruTemin.Core.Services;

namespace DogruTemin.Core.Modules.Records;

public sealed record RecordOutputSummary(bool IsCurrent, string PdfPath, string PdfHash,
    string SnapshotHash, IReadOnlyDictionary<string, string> PdfFileHashes);

public sealed record RecordSummary(string RecordId, string OperationNumber, string JobTitle,
    DateTime? ApprovalDate, DateTime LastSavedAt, int ProductCount, int FirmCount,
    decimal ApproximateTotal, decimal FinalTotal, RecordOutputSummary? Output)
{
    public static RecordSummary From(ProcurementData data)
    {
        var calculation = ProcurementEngine.Calculate(data);
        var output = data.LastOutput is { } saved
            ? new RecordOutputSummary(RecordIntegrity.HasCurrentOutput(data), saved.PdfPath, saved.PdfHash,
                saved.SnapshotHash, new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(saved.PdfFileHashes)))
            : null;
        return new RecordSummary(data.RecordId, data.OperationNumber, data.JobTitle, data.Dates.ApprovalDate,
            data.LastSavedAt ?? data.CreatedAt,
            data.Products.Count(product => !string.IsNullOrWhiteSpace(product.Name)),
            data.Firms.Count(firm => !string.IsNullOrWhiteSpace(firm.Name)),
            calculation.ApproximateCostTotal, calculation.MarketResultTotal, output);
    }
}
