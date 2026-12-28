using DogruTemin.Wpf.Models;
using ProcurementData = DogruTemin.Core.Models.ProcurementData;
using OutputDocumentType = DogruTemin.Core.Models.OutputDocumentType;
using FirmOfferCore = DogruTemin.Core.Models.FirmOffer;
using AppSettings = DogruTemin.Core.Models.ApplicationSettings;
using DogruTemin.Core.Services;
using DogruTemin.Wpf.Services;
using Microsoft.Win32;
using System.Windows.Documents;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;

namespace DogruTemin.Wpf.Features.Workspace;
internal sealed partial class WorkspaceModule
{
    public bool TrySaveOperation(bool archive = false)
    {
        try
        {
            if (!Context.Institution.TryCommitCommissionEdits())
            {
                Context.Navigation.ShowView("Institution");
                return false;
            }

            if (!Context.OfferEditor.TryCommitOfferGrid())
            {
                Context.Navigation.ShowView("Offers");
                return false;
            }

            var offerChanged = Context.Session.OfferEditorDirty;
            if (offerChanged && !Context.OfferEditor.SaveOfferEditor(true))
            {
                Context.Navigation.ShowView("Offers");
                return false;
            }

            var productChanged = Context.Session.ProductEditorDirty;
            if (productChanged && !Context.Catalog.TryApplyProductEditor())
            {
                Context.Navigation.ShowView("General");
                return false;
            }

            if (Context.Session.FirmEditorDirty && !Context.Catalog.TryApplyFirmEditor())
            {
                Context.Navigation.ShowView("Firms");
                return false;
            }

            if (productChanged && Context.OfferEditor.EditingFirmId is not null)
                Context.OfferEditor.PrepareOffersView();

            var data = BuildDataFromUi();
            var datesConfirmed = false;
            var saveResult = Context.Records.Save(data, data.AutoBackup, archive: archive);
            if (saveResult.RequiresWarningConfirmation)
            {
                var action = archive ? "işlem arşivlensin" : "taslak kaydedilsin";
                var answer = MessageBox.Show("Tarih sıralamasında kontrol edilmesi gereken noktalar var:\n\n" + string.Join("\n", saveResult.Warnings.Select(i => "• " + i.Message)) + $"\n\nYine de {action} mi?", "DoğruTemin - Tarih sırası", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes)
                    return false;
                datesConfirmed = true;
                saveResult = Context.Records.Save(data, data.AutoBackup, allowDateWarnings: true, archive: archive);
            }

            if (saveResult.RequiresReplacementConfirmation && Context.Session.ArchiveEditRecordId == data.RecordId)
                saveResult = Context.Records.Save(data, data.AutoBackup, allowDateWarnings: datesConfirmed, confirmReplacement: true);
            if (saveResult.RequiresReplacementConfirmation)
            {
                var answer = MessageBox.Show($"'{data.JobTitle}' işleminin kayıtlı bilgileri değiştirilecek.\n\nDüzeltilmiş kayıt mevcut kaydın yerini alacak; arşivde ayrı bir eski sürüm tutulmayacak. Önceki PDF ve basılı belgeler yeni bilgileri temsil etmeyecek; belgeleri yeniden üretmeniz gerekir. Mevcut güvenlik yedekleme ayarı korunur.\n\nDeğişiklikler kaydedilsin mi?", "DoğruTemin - Kaydın üzerine yazma onayı", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                if (answer != MessageBoxResult.Yes)
                    return false;
                saveResult = Context.Records.Save(data, data.AutoBackup, allowDateWarnings: datesConfirmed, confirmReplacement: true);
            }

            if (!saveResult.SavedSuccessfully)
            {
                MessageBox.Show(string.Join("\n", saveResult.BlockingIssues.Take(ProcurementLimits.MaxProducts).Select(i => "• " + i.Message)), "DoğruTemin - Geçersiz veri", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            var savedData = saveResult.Data!;
            Context.Session.RecordId = savedData.RecordId;
            Context.Session.Revision = savedData.Revision;
            Context.Session.LastOutput = savedData.LastOutput;
            Context.Session.CreatedAt = savedData.CreatedAt;
            Context.Session.OperationNumber = savedData.OperationNumber;
            UpdateDerivedState(savedData);
            SetSavedStatus(savedData.LastSavedAt);
            if (offerChanged)
                Context.OfferEditor.ShowOfferSaved();
            Context.Archive.RefreshArchiveRecords();
            if (!string.IsNullOrWhiteSpace(saveResult.BackupWarning))
            {
                MessageBox.Show("Kayıt tamamlandı; ancak otomatik yedekleme sırasında uyarı oluştu:\n\n" + saveResult.BackupWarning, "DoğruTemin - Yedekleme Uyarısı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return true;
        }
        catch (Exception ex)
        {
            SetSaveErrorStatus();
            MessageBox.Show("Kayıt sırasında hata oluştu: " + ex.Message, "DoğruTemin", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }
}
