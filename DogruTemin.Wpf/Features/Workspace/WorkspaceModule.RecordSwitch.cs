using DogruTemin.Core.Services;
using System.IO;
using System.Windows;

namespace DogruTemin.Wpf.Features.Workspace;
internal sealed partial class WorkspaceModule
{
    public bool ConfirmRecordSwitch()
    {
        if (!HasActiveOperation)
            return true;

        if (!HasUnsavedWork() && Context.Session.IsEditingArchiveRecord &&
            Context.Storage.LoadRecord(Context.Session.RecordId, out _) is { } archived &&
            RecordIntegrity.ContentHash(archived) == RecordIntegrity.ContentHash(BuildDataFromUi()))
            return true;

        var result = MessageBox.Show(Context.Window,
            "Başka bir işlem açmadan önce aktif işlemle ne yapmak istersiniz?\n\nEVET: Aktif işlemi arşivlemek için Çıktılar paneline git\nHAYIR: Aktif çalışmadan vazgeç ve seçilen işlemi aç\nİPTAL: Aktif işleme dön",
            "DoğruTemin - İşlem değiştir", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        if (result == MessageBoxResult.Yes)
            Context.Navigation.ShowView("Output");
        return result == MessageBoxResult.No;
    }
    public bool ConfirmUnsavedWork(string actionText, string title)
    {
        if (!HasUnsavedWork())
            return true;
        var result = MessageBox.Show($"Kaydedilmemiş değişiklikler var.\n\nEVET: Kaydet ve {actionText}\nHAYIR: Kaydetmeden {actionText}\nİPTAL: Programa dön", title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (result == MessageBoxResult.Cancel)
            return false;
        return result == MessageBoxResult.No || TrySaveOperation();
    }

    public bool HasUnsavedWork() => Context.Session.HasUnsavedWork;
    public bool HasActiveOperation => HasUnsavedWork() || !string.IsNullOrWhiteSpace(Context.Session.RecordId);

    public bool TryArchiveOperation()
    {
        if (!HasActiveOperation || !TrySaveOperation(archive: true))
            return false;

        try
        {
            Context.Storage.ClearActiveFile();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(Context.Window, "İşlem arşivlendi ancak aktif çalışma kopyası kapatılamadı. Yeniden deneyebilirsiniz.\n\n" + ex.Message,
                "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        Context.State.SuppressDirtyTracking = true;
        try
        {
            InitializeBlankState(Context.State.Settings);
            Context.OfferEditor.PrepareOffersView();
        }
        finally
        {
            Context.State.SuppressDirtyTracking = false;
        }
        Context.Documents.ResetAfterArchiving();
        UpdateDerivedState();
        ShowSavedStatus();
        Context.Archive.RefreshArchiveRecords();
        return true;
    }
}
