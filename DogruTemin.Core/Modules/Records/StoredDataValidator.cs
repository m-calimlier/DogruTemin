using System.Text.Json;
using DogruTemin.Core.Models;

namespace DogruTemin.Core.Services;

public static class StoredDataValidator
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static ProcurementData ReadRecord(string json)
    {
        var data = ReadObject<ProcurementData>(json);
        SchemaMigrationService.Migrate(data);
        ProcurementDataNormalizer.Normalize(data);
        return data;
    }

    public static void ValidateFile(string file)
    {
        var json = File.ReadAllText(file);
        var name = Path.GetFileName(file);
        if (name.Equals("aktif_islem.json", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("islem_", StringComparison.OrdinalIgnoreCase))
        {
            ReadRecord(json);
            return;
        }
        if (name.Equals("uygulama_ayarlari.json", StringComparison.OrdinalIgnoreCase))
        {
            var settings = ReadObject<ApplicationSettings>(json);
            if (settings.SchemaVersion > 1)
                throw new InvalidDataException("Ayar dosyası daha yeni bir uygulama sürümü gerektiriyor.");
            if (settings.DefaultInspectionCommission?.Any(m => m is null) == true
                || settings.DefaultMarketCommission?.Any(m => m is null) == true)
                throw new InvalidDataException("Varsayılan komisyonda boş satır var.");
            return;
        }
        if (name.Equals("kurum_ayarlari.json", StringComparison.OrdinalIgnoreCase))
        {
            ReadObject<InstitutionInfo>(json);
            return;
        }
        using var document = JsonDocument.Parse(json);
    }

    private static T ReadObject<T>(string json) where T : class =>
        JsonSerializer.Deserialize<T>(json, JsonOptions)
        ?? throw new InvalidDataException("Veri dosyasında boş kayıt var.");
}
