using DogruTemin.Core.Modules.Archive;
using DogruTemin.Core.Modules.Records;
using DogruTemin.Core.Models;
using DogruTemin.Core.Services;
using DogruTemin.Wpf.Services;
using System;
using System.IO;
using System.Windows;
using System.Windows.Data;

namespace DogruTemin.Wpf.Features;
internal sealed partial class WorkspaceContext
{
    internal void Initialize()
    {
        Window.SourceInitialized += Shell.MainWindow_SourceInitialized;
        Shell.ApplyTaskbarIcon();
        Shell.ConfigureFixedWindowForCurrentScreen();
        Shell.UpdateMaximizeRestoreButton();
        Window.DataContext = State;
        Documents.InitializeDocumentPreviews();
        HybridTableService.Apply(Window);
        Archive._archiveView = CollectionViewSource.GetDefaultView(State.ArchiveRecords);
        Archive._archiveView.Filter = Archive.ArchiveRecordMatchesFilter;
        var startupSafety = SafetyService.InitializeAndCheck();
        RecoverySessionService.Begin(Storage, () => SafetyService);
        Window.Loaded += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(RecoverySessionService.PendingNotice))
            {
                MessageBox.Show(Window, RecoverySessionService.PendingNotice!, "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Warning);
                RecoverySessionService.ClearPendingNotice();
            }
        };
        State.Settings = Storage.LoadSettings();
        foreach (System.Windows.Controls.ComboBoxItem item in View<System.Windows.Controls.ComboBox>("WindowSizeChoice").Items)
            if ((string)item.Tag == State.Settings.WindowSizePreference)
                View<System.Windows.Controls.ComboBox>("WindowSizeChoice").SelectedItem = item;
        Window.Loaded += (_, _) => ResponsiveLayoutService.ApplyPreference(Window, State.Settings.WindowSizePreference);
        State.SuppressDirtyTracking = true;
        var loaded = Storage.Load(out var loadWarning);
        if (loaded is null)
        {
            Workspace.InitializeBlankState(State.Settings);
        }
        else
        {
            Workspace.ApplyDataToUi(loaded);
            if (Storage.LoadRecord(loaded.RecordId, out _) is not null)
                Session.BeginArchiveEdit(loaded.RecordId);
        }

        View<System.Windows.Controls.TextBlock>("ProductCountText").Text = $"{State.Products.Count} / 10 ürün";
        State.SuppressDirtyTracking = false;
        Workspace.UpdateDerivedState();
        Workspace.ShowSavedStatus();
        Archive.RefreshArchiveRecords();
        Statistics.RefreshStatisticsYears();
        Safety.UpdateSafetyPanel(startupSafety);
        Shell.ShowView("Home");
        var selfTest = EngineSelfTest.Run();
        if (!selfTest.Success)
            MessageBox.Show("C# hesap motoru öz testi başarısız: " + selfTest.Message, "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Error);
        if (!string.IsNullOrWhiteSpace(loadWarning))
            MessageBox.Show(loadWarning, "DoğruTemin - Veri kurtarma", MessageBoxButton.OK, MessageBoxImage.Warning);
        if (!startupSafety.IsHealthy)
            MessageBox.Show(startupSafety.Message, "DoğruTemin - Veri Güvenliği", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
