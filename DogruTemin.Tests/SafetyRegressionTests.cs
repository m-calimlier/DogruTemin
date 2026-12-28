using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using DogruTemin.Core.Models;
using DogruTemin.Core.Services;
using DogruTemin.Wpf.Services;

namespace DogruTemin.Tests;

public sealed class SafetyRegressionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "DogruTemin_SafetyRegression_" + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("aktif_islem.json", "[]")]
    [InlineData("aktif_islem.json", "null")]
    [InlineData("aktif_islem.json", "{\"SchemaVersion\":999}")]
    [InlineData("aktif_islem.json", "{\"Products\":[null]}")]
    [InlineData("aktif_islem.json", "{\"Products\":[{\"Quantity\":{}}]}")]
    [InlineData("aktif_islem.json", "{\"Firms\":[{\"Offers\":[null]}]}")]
    [InlineData("aktif_islem.json", "{\"MarketCommission\":[null]}")]
    [InlineData("İşlemler/islem_original.json", "{\"SchemaVersion\":999}")]
    [InlineData("uygulama_ayarlari.json", "[]")]
    [InlineData("uygulama_ayarlari.json", "{\"SchemaVersion\":999}")]
    [InlineData("uygulama_ayarlari.json", "{\"DefaultMarketCommission\":[null]}")]
    [InlineData("kurum_ayarlari.json", "[]")]
    public void InvalidModelIsRejectedByRestoreAndIntegrityWithoutChangingCurrentData(string name, string json)
    {
        var storage = NewStorage();
        storage.Save(new ProcurementData { RecordId = "original", JobTitle = "Korunacak kayıt" }, false);
        var activeBefore = File.ReadAllBytes(storage.ActiveFile);
        var record = Path.Combine(storage.RecordsFolder, "islem_original.json");
        var archiveBefore = File.ReadAllBytes(record);
        var zipPath = Path.Combine(_root, Guid.NewGuid().ToString("N") + ".zip");
        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry(name).Open()))
            writer.Write(json);

        var safety = new ApplicationSafetyService(storage);
        var result = safety.RestoreFromBackup(zipPath);

        Assert.False(result.Success);
        Assert.Equal(activeBefore, File.ReadAllBytes(storage.ActiveFile));
        Assert.Equal(archiveBefore, File.ReadAllBytes(record));
        File.WriteAllText(Path.Combine(storage.DataFolder, name), json);
        Assert.False(safety.CheckIntegrity().IsHealthy);
    }

    [Fact]
    public void LegacyPartialRecordCanBeRestoredWithoutRewritingItsSource()
    {
        var storage = NewStorage();
        const string legacy = "{\"schemaversion\":1,\"recordid\":\"legacy\",\"jobtitle\":\"Taslak\"}";
        var zipPath = Path.Combine(_root, "legacy.zip");
        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry("Veri/aktif_islem.json").Open()))
            writer.Write(legacy);

        var safety = new ApplicationSafetyService(storage);
        Assert.True(safety.RestoreFromBackup(zipPath).Success);
        Assert.True(safety.CheckIntegrity().IsHealthy);
        Assert.Equal("Taslak", storage.Load(out _)?.JobTitle);
        Assert.Equal(legacy, File.ReadAllText(storage.ActiveFile));
    }

    [Fact]
    public void FailedBackupReplacementPreservesExistingZipAndRemovesTemporaryFiles()
    {
        var storage = NewStorage();
        storage.Save(new ProcurementData { RecordId = "safe" }, false);
        var safety = new ApplicationSafetyService(storage);
        var path = safety.CreateManualSafetyBackup();
        var before = File.ReadAllBytes(path);
        using (var locked = new FileStream(storage.ActiveFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var create = typeof(ApplicationSafetyService).GetMethod("CreateDataBackup", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.Throws<TargetInvocationException>(() => create.Invoke(safety, new object[] { path }));
        }

        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp"));
        using var zip = ZipFile.OpenRead(path);
        Assert.Contains(zip.Entries, entry => entry.FullName == "aktif_islem.json");
    }

    [Fact]
    public void ArchiveBackupFailurePreservesExistingDestination()
    {
        var storage = NewStorage();
        storage.Save(new ProcurementData { RecordId = "safe" }, false);
        var path = Path.Combine(storage.BackupFolder, "archive.zip");
        Assert.True(storage.ExportArchiveBackup(path, out _));
        var before = File.ReadAllBytes(path);
        using (var locked = new FileStream(storage.ActiveFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.False(storage.ExportArchiveBackup(path, out _));
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void RapidManualBackupsHaveDistinctNamesAndReadableContents()
    {
        var storage = NewStorage();
        storage.Save(new ProcurementData { RecordId = "safe" }, false);
        var safety = new ApplicationSafetyService(storage);
        var paths = Enumerable.Range(0, 3).Select(_ => safety.CreateManualSafetyBackup()).ToArray();
        Assert.Equal(paths.Length, paths.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var path in paths)
        {
            using var zip = ZipFile.OpenRead(path);
            using var reader = new StreamReader(zip.GetEntry("aktif_islem.json")!.Open());
            Assert.Equal("safe", JsonSerializer.Deserialize<ProcurementData>(reader.ReadToEnd())!.RecordId);
        }
    }

    private StorageService NewStorage() => new(Path.Combine(_root, Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, true);
    }
}
