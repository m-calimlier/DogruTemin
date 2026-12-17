using DogruTemin.Core.Models;
using DogruTemin.Core.Services;

namespace DogruTemin.Tests;

public class StorageServiceTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "DogruTeminTests_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ExplicitRootCreatesExpectedFolderStructure()
    {
        var root = Path.Combine(_temp, "root");
        var storage = new StorageService(root);

        Assert.Equal(Path.GetFullPath(root), storage.RootFolder);
        Assert.True(Directory.Exists(storage.DataFolder));
        Assert.True(Directory.Exists(storage.RecordsFolder));
        Assert.True(Directory.Exists(storage.BackupFolder));
        Assert.True(Directory.Exists(storage.PdfFolder));
        Assert.Equal(Path.Combine(root, "Çıktılar"), storage.PdfFolder);
        Assert.True(Directory.Exists(storage.LogFolder));
    }

    [Fact]
    public void SaveCreatesActiveAndArchiveRecord()
    {
        var storage = new StorageService(Path.Combine(_temp, "save"));
        var data = new ProcurementData { RecordId = "abc", JobTitle = "Test alımı" };

        storage.Save(data, createBackup: false);

        Assert.True(File.Exists(storage.ActiveFile));
        Assert.Contains(storage.ListRecords(), record => record.RecordId == "abc");
        Assert.Equal("Test alımı", storage.Load(out _)?.JobTitle);
    }

    [Fact]
    public void LegacyMigrationCopiesWithoutOverwritingExistingFiles()
    {
        var legacy = Path.Combine(_temp, "legacy");
        var preferred = Path.Combine(_temp, "preferred");
        Directory.CreateDirectory(Path.Combine(legacy, "Veri"));
        Directory.CreateDirectory(Path.Combine(preferred, "Veri"));
        File.WriteAllText(Path.Combine(legacy, "Veri", "eski.txt"), "legacy");
        File.WriteAllText(Path.Combine(legacy, "Veri", "ortak.txt"), "legacy-value");
        File.WriteAllText(Path.Combine(preferred, "Veri", "ortak.txt"), "preferred-value");

        _ = new StorageService(preferred, legacy);

        Assert.Equal("legacy", File.ReadAllText(Path.Combine(preferred, "Veri", "eski.txt")));
        Assert.Equal("preferred-value", File.ReadAllText(Path.Combine(preferred, "Veri", "ortak.txt")));
        Assert.Equal("legacy-value", File.ReadAllText(Path.Combine(legacy, "Veri", "ortak.txt")));
    }

    [Fact]
    public void LoadReconcilesAnOlderActiveCopyWithTheSameArchiveRecord()
    {
        var storage = new StorageService(Path.Combine(_temp, "revision"));
        var data = new ProcurementData { RecordId = "revision", JobTitle = "İlk sürüm" };
        storage.Save(data, createBackup: false);
        var stale = File.ReadAllBytes(storage.ActiveFile);
        data.JobTitle = "Yeni sürüm";
        storage.Save(data, createBackup: false);
        File.WriteAllBytes(storage.ActiveFile, stale);

        var recovered = Assert.IsType<ProcurementData>(storage.Load(out var warning));
        Assert.Equal(data.Revision, recovered.Revision);
        Assert.Equal("Yeni sürüm", recovered.JobTitle);
        Assert.NotNull(warning);
    }

    [Fact]
    public void ArchiveIndexRefreshesAfterSaveAndDelete()
    {
        var storage = new StorageService(Path.Combine(_temp, "summary"));
        var data = new ProcurementData { RecordId = "summary", JobTitle = "Önceki başlık" };
        storage.Save(data, createBackup: false);
        var previous = Assert.Single(storage.ListRecordSummaries());
        Assert.Same(previous, Assert.Single(storage.ListRecordSummaries()));
        data.JobTitle = "Güncel başlık";
        storage.Save(data, createBackup: false);

        Assert.Equal("Güncel başlık", Assert.Single(storage.ListRecordSummaries()).JobTitle);
        Assert.Equal("Önceki başlık", previous.JobTitle);
        Assert.True(storage.DeleteRecord(data.RecordId));
        Assert.Empty(storage.ListRecordSummaries());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestoreSwapFailurePreservesTheOriginalDirectory(bool firstMoveFails)
    {
        var root = Path.Combine(_temp, "swap");
        var active = Path.Combine(root, "Veri");
        var staging = Path.Combine(root, "Aday");
        var previous = Path.Combine(root, "Önceki");
        Directory.CreateDirectory(active);
        var original = Path.Combine(active, "kayit.txt");
        File.WriteAllText(original, "orijinal");
        if (firstMoveFails)
        {
            Directory.CreateDirectory(previous);
            File.WriteAllText(Path.Combine(previous, "mevcut.txt"), "koru");
            Directory.CreateDirectory(staging);
        }

        Assert.ThrowsAny<IOException>(() =>
            DogruTemin.Wpf.Services.ApplicationSafetyService.ReplaceDataDirectory(active, staging, previous));
        Assert.Equal("orijinal", File.ReadAllText(original));
        Assert.Equal(firstMoveFails, Directory.Exists(previous));
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_temp)) Directory.Delete(_temp, true); } catch { }
        GC.SuppressFinalize(this);
    }
}
