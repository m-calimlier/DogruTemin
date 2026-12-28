using AppSettings = DogruTemin.Core.Models.ApplicationSettings;
using DogruTemin.Core.Services;
using DogruTemin.Wpf.Models;
using DogruTemin.Wpf.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DogruTemin.Wpf.Features.Institution;
internal sealed partial class InstitutionModule
{
    internal DogruTemin.Core.Models.InstitutionInfo BuildInstitutionFromUi() => new()
    {
        TopAuthority = View<System.Windows.Controls.TextBox>("InstitutionTopAuthorityBox").Text.Trim(),
        ShortName = View<System.Windows.Controls.TextBox>("InstitutionFullNameBox").Text.Trim(),
        FullName = View<System.Windows.Controls.TextBox>("InstitutionFullNameBox").Text.Trim(),
        Province = View<System.Windows.Controls.TextBox>("InstitutionProvinceBox").Text.Trim(),
        Address = View<System.Windows.Controls.TextBox>("InstitutionAddressBox").Text.Trim(),
        Phone = View<System.Windows.Controls.TextBox>("InstitutionPhoneBox").Text.Trim(),
        Email = View<System.Windows.Controls.TextBox>("InstitutionEmailBox").Text.Trim().ToLowerInvariant(),
        AuthorizedName = View<System.Windows.Controls.TextBox>("AuthorizedNameBox").Text.Trim(),
        AuthorizedDuty = View<System.Windows.Controls.TextBox>("AuthorizedDutyBox").Text.Trim(),
        AuthorizedTitle = View<System.Windows.Controls.TextBox>("AuthorizedTitleBox").Text.Trim()
    };
    internal void CommissionGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (!Context.State.SuppressDirtyTracking)
            Context.Workspace.MarkDirty();
    }

    internal void CommissionTitle_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!Context.State.SuppressDirtyTracking)
            Context.Workspace.MarkDirty();
    }

    internal bool TryCommitCommissionEdits()
    {
        foreach (var name in new[] { "InspectionCommissionGrid", "MarketCommissionGrid" })
        {
            var grid = View<DataGrid>(name);
            if (grid.CommitEdit(DataGridEditingUnit.Cell, true) && grid.CommitEdit(DataGridEditingUnit.Row, true))
                continue;

            MessageBox.Show(Context.Window, "Komisyon tablosundaki girişi kontrol edin.", "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    internal void SaveApplicationSettings_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryCommitCommissionEdits())
                return;

            var settings = new AppSettings
            {
                WindowSizePreference = Context.State.Settings.WindowSizePreference,
                Institution = BuildInstitutionFromUi(),
                DefaultUnit = Context.State.Settings.DefaultUnit,
                SubmittedByName = View<System.Windows.Controls.TextBox>("ApprovalSubmittedByNameBox").Text.Trim(),
                SubmittedByTitle = View<System.Windows.Controls.TextBox>("ApprovalSubmittedByTitleBox").Text.Trim(),
                DefaultInspectionCommission = SnapshotCommission(Context.State.InspectionCommission),
                DefaultMarketCommission = SnapshotCommission(Context.State.MarketCommission)
            };
            Context.Storage.SaveSettings(settings);
            Context.State.Settings = settings;
            UiNotificationService.Show(Context.Window, "Kurum ve komisyon bilgileri kaydedildi. Yeni işlemlerde otomatik kullanılacak.", TimeSpan.FromSeconds(4));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Kurum bilgileri kaydedilemedi: " + ex.Message, "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static List<DogruTemin.Core.Models.CommissionMember> SnapshotCommission(IEnumerable<CommissionMember> members) =>
        members.Select(member => new DogruTemin.Core.Models.CommissionMember
        {
            No = member.No,
            Name = member.Name.Trim(),
            Title = member.Title.Trim()
        }).ToList();

    internal void ApplyWindowSettings_Click(object sender, RoutedEventArgs e)
    {
        var preference = (View<System.Windows.Controls.ComboBox>("WindowSizeChoice").SelectedItem as ComboBoxItem)?.Tag as string ?? "Auto";
        try
        {
            Context.State.Settings.WindowSizePreference = preference;
            Context.Storage.SaveSettings(Context.State.Settings);
            ResponsiveLayoutService.ApplyPreference(Context.Window, preference);
            UiNotificationService.Show(Context.Window, "Pencere ayarı kaydedildi ve uygulandı.", TimeSpan.FromSeconds(4));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Pencere ayarı kaydedilemedi: " + ex.Message, "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
