using DogruTemin.Core.Models;

namespace DogruTemin.Core.Services;

internal static class ProcurementDataNormalizer
{
    internal static void Normalize(ProcurementData data)
    {
        ProcurementLimits.EnsureCapacity(data);
        data.SchemaVersion = SchemaMigrationService.CurrentSchemaVersion;
        if (string.IsNullOrWhiteSpace(data.RecordId))
            data.RecordId = Guid.NewGuid().ToString("N");
        if (data.RecordId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || data.RecordId is "." or "..")
            throw new InvalidDataException("Geçersiz işlem kimliği.");
        if (data.CreatedAt == default)
            data.CreatedAt = data.LastSavedAt ?? DateTime.Now;
        data.Products ??= new();
        data.Firms ??= new();
        data.InspectionCommission ??= new();
        data.MarketCommission ??= new();
        data.Dates ??= new();
        data.Institution ??= new();
        data.ApprovalDocument ??= new();
        if (data.Products.Any(p => p is null) || data.Firms.Any(f => f is null)
            || data.InspectionCommission.Any(m => m is null) || data.MarketCommission.Any(m => m is null))
            throw new InvalidDataException("Kayıtta boş ürün, firma veya komisyon satırı var.");
        for (var i = 0; i < data.Products.Count; i++)
        {
            data.Products[i].No = i + 1;
            if (string.IsNullOrWhiteSpace(data.Products[i].Id))
                data.Products[i].Id = Guid.NewGuid().ToString("N");
        }
        for (var i = 0; i < data.Firms.Count; i++)
        {
            var firm = data.Firms[i];
            firm.No = i + 1;
            if (string.IsNullOrWhiteSpace(firm.Id))
                firm.Id = Guid.NewGuid().ToString("N");
            firm.Offers ??= new();
            if (firm.Offers.Any(o => o is null))
                throw new InvalidDataException("Kayıtta boş teklif satırı var.");
            if (firm.Offers.Any(o =>
                (o.ApproximateUnitPrice.HasValue && !ProcurementLimits.HasMoneyPrecision(o.ApproximateUnitPrice.Value))
                || (o.FinalUnitPrice.HasValue && !ProcurementLimits.HasMoneyPrecision(o.FinalUnitPrice.Value))))
                throw new InvalidDataException("Kayıtta iki ondalıktan fazla birim fiyat var. Fiyatlar yuvarlanmadı; kaynak dosya korunuyor.");
        }
        data.Dates.ApprovalNo = TextNormalizer.Hys(data.Dates.ApprovalNo);
    }
}
