using System.Text.Json;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DogruTemin.Core.Models;
using DogruTemin.Core.Services;
using DogruTemin.Wpf.Models;
using DogruTemin.Wpf.Services;

namespace DogruTemin.Wpf.Features.Documents;
internal sealed partial class DocumentsModule
{
    public ObservableCollection<DocumentPreviewItem> PreparationPreviews { get; } = new()
    {
        new(OutputDocumentType.ApproximateRequest, "Yaklaşık Maliyet Talep Yazısı"),
        new(OutputDocumentType.FirmOfferForm, "Firma Teklif Formu")
    };
    public ObservableCollection<DocumentPreviewItem> FinalPreviews { get; } = new()
    {
        new(OutputDocumentType.ApproximateCostSheet, "Yaklaşık Maliyet Hesap Cetveli"),
        new(OutputDocumentType.ApprovalDocument, "Onay Belgesi"),
        new(OutputDocumentType.MarketResearchReport, "Piyasa Fiyat Araştırması Tutanağı"),
        new(OutputDocumentType.InspectionAcceptanceReport, "Muayene ve Kabul Tutanağı")
    };

    private DispatcherTimer? _previewTimer;
    private bool _previewsDirty = true;
    private bool _previewRendering;
    private bool _previewClosed;
    private long _previewGeneration;
    private readonly Dictionary<OutputDocumentType, string> _renderedInputs = new();
    private readonly Dictionary<OutputDocumentType, DocumentPreviewWindow> _previewWindows = new();
    internal void InitializeDocumentPreviews()
    {
        _previewTimer = new DispatcherTimer(DispatcherPriority.Background, Context.Window.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(450)
        };
        _previewTimer.Tick += async (_, _) =>
        {
            _previewTimer.Stop();
            await RefreshPreviewBatchAsync();
        };
        ObservePreviewItems(Context.State.Products);
        ObservePreviewItems(Context.State.Firms);
        ObservePreviewItems(Context.State.InspectionCommission);
        ObservePreviewItems(Context.State.MarketCommission);
        ObservePreviewItems(Context.State.OfferRows);
        Context.Window.Closed += (_, _) =>
        {
            _previewClosed = true;
            _previewTimer.Stop();
            foreach (var popup in _previewWindows.Values.ToArray())
                popup.Close();
        };
    }

    private void ObservePreviewItems<T>(ObservableCollection<T> collection)
    {
        var observed = new HashSet<INotifyPropertyChanged>(ReferenceEqualityComparer.Instance);
        void UpdateSubscriptions()
        {
            var current = collection.OfType<INotifyPropertyChanged>()
                .ToHashSet<INotifyPropertyChanged>(ReferenceEqualityComparer.Instance);
            foreach (var item in observed.Except(current, ReferenceEqualityComparer.Instance).OfType<INotifyPropertyChanged>())
                item.PropertyChanged -= PreviewSourceChanged;
            foreach (var item in current.Except(observed, ReferenceEqualityComparer.Instance).OfType<INotifyPropertyChanged>())
                item.PropertyChanged += PreviewSourceChanged;
            observed = current;
        }

        UpdateSubscriptions();
        collection.CollectionChanged += (_, _) =>
        {
            UpdateSubscriptions();
            InvalidateDocumentPreviews();
        };
    }

    internal void PreviewSourceChanged(object? sender, PropertyChangedEventArgs e) => InvalidateDocumentPreviews();
    internal void InvalidateDocumentPreviews()
    {
        _previewsDirty = true;
        _previewGeneration++;
        if (_previewTimer is null || Context.State.SuppressDirtyTracking || !Context.Window.IsLoaded)
            return;
        _previewTimer.Stop();
        if (Context.Navigation.CurrentView == "Output" || _previewWindows.Count > 0)
            _previewTimer.Start();
    }

    internal DogruTemin.Core.Models.ProcurementData BuildPreviewData()
    {
        var data = Context.Workspace.BuildDataFromUi();
        if (Context.Session.OfferEditorDirty && Context.OfferEditor.EditingFirmId is not null)
        {
            var firm = data.Firms.FirstOrDefault(f => f.Id == Context.OfferEditor.EditingFirmId);
            if (firm is not null)
            {
                firm.OfferDate = View<DogruTemin.Wpf.LargeDatePicker>("OfferDatePicker").SelectedDate;
                firm.TaxOffice = View<System.Windows.Controls.TextBox>("OfferTaxOfficeBox").Text.Trim();
                foreach (var row in Context.State.OfferRows)
                {
                    var offer = firm.Offers.FirstOrDefault(o => o.ProductId == row.ProductId);
                    if (offer is null)
                    {
                        offer = new FirmOffer
                        {
                            ProductId = row.ProductId
                        };
                        firm.Offers.Add(offer);
                    }

                    offer.ApproximateUnitPrice = NumberParser.TryPositiveDecimal(row.ApproximatePrice, out var approximate) ? approximate : null;
                    offer.FinalUnitPrice = NumberParser.TryPositiveDecimal(row.FinalPrice, out var final) ? final : null;
                }
            }
        }

        return data;
    }

    private static string PreviewInputs(ProcurementData data, OutputDocumentType type)
    {
        var dates = data.Dates;
        object specific = type switch
        {
            OutputDocumentType.ApproximateRequest => new { dates.AssignmentDate, dates.AssignmentNo, data.MarketCommission },
            OutputDocumentType.FirmOfferForm => new { dates.ApprovalDate, dates.ApprovalNo, data.MarketCommission },
            OutputDocumentType.ApproximateCostSheet => new { dates.CostCalculationDate, data.Firms, data.MarketCommission },
            OutputDocumentType.ApprovalDocument => new { dates.ApprovalDocumentDate, data.Firms, data.ApprovalDocument, data.MarketCommission, data.InspectionCommission },
            OutputDocumentType.MarketResearchReport => new { dates.ApprovalDate, dates.ApprovalNo, dates.MarketReportDate, data.Firms, data.PreferredWinnerFirmId, data.MarketCommission },
            OutputDocumentType.InspectionAcceptanceReport => new { dates.AssignmentDate, dates.AssignmentNo, dates.ApprovalDate, dates.ApprovalNo, dates.InspectionReportDate, dates.DeliveryDate, data.Firms, data.PreferredWinnerFirmId, data.InspectionCommission },
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
        return JsonSerializer.Serialize(new { data.JobTitle, data.Institution, data.Products, specific });
    }

    private IEnumerable<(DocumentPreviewItem Item, string Inputs)> ChangedPreviews(ProcurementData data)
    {
        foreach (var item in Context.State.PreparationPreviews.Concat(Context.State.FinalPreviews))
        {
            var inputs = PreviewInputs(data, item.Type);
            if (!_renderedInputs.TryGetValue(item.Type, out var rendered) || rendered != inputs)
                yield return (item, inputs);
        }
    }

    private static (BitmapSource? Image, string Message) RenderPreview(ProcurementData data, OutputDocumentType type)
    {
        try
        {
            var document = OfficialDocumentService.BuildDocument(data, new[] { type });
            var page = (FixedPage)document.Pages[0].Child;
            const int width = 1100;
            var height = (int)Math.Ceiling(width * page.Height / page.Width);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                var bounds = new Rect(0, 0, width, height);
                context.DrawRectangle(Brushes.White, null, bounds);
                context.DrawRectangle(new VisualBrush(page) { Stretch = Stretch.Fill }, null, bounds);
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return (bitmap, "Canlı önizleme • büyütmek için tıklayın");
        }
        catch (Exception error)
        {
            return (null, "Önizleme hazırlanamadı: " + error.Message);
        }
    }

    private void ApplyPreview(DocumentPreviewItem item, string inputs, (BitmapSource? Image, string Message) result)
    {
        if (result.Image is not null)
            _renderedInputs[item.Type] = inputs;
        else
            _renderedInputs.Remove(item.Type);
        item.Update(result.Image, result.Message);
    }

    // Explicit refresh is also used by the review and test tools.
    internal void RefreshDocumentPreviews()
    {
        if (!_previewsDirty || Context.State.SuppressDirtyTracking)
            return;
        _previewTimer?.Stop();
        _previewGeneration++;
        var data = BuildPreviewData();
        foreach (var (item, inputs) in ChangedPreviews(data))
            ApplyPreview(item, inputs, RenderPreview(data, item.Type));
        _previewsDirty = false;
    }

    private async Task RefreshPreviewBatchAsync()
    {
        if (_previewRendering || _previewClosed || !_previewsDirty || Context.State.SuppressDirtyTracking)
            return;
        var data = BuildPreviewData();
        var changes = ChangedPreviews(data).ToArray();
        var generation = _previewGeneration;
        _previewsDirty = false;
        if (changes.Length == 0)
            return;

        _previewRendering = true;
        try
        {
            var completion = new TaskCompletionSource<(BitmapSource? Image, string Message)[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            var worker = new Thread(() =>
            {
                completion.SetResult(changes.Select(change => RenderPreview(data, change.Item.Type)).ToArray());
            }) { IsBackground = true, Name = "DoğruTemin belge önizleme" };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            var results = await completion.Task;
            if (_previewClosed || generation != _previewGeneration)
                return;
            for (var i = 0; i < changes.Length; i++)
                ApplyPreview(changes[i].Item, changes[i].Inputs, results[i]);
        }
        finally
        {
            _previewRendering = false;
            if (!_previewClosed && _previewsDirty &&
                (Context.Navigation.CurrentView == "Output" || _previewWindows.Count > 0))
                _previewTimer?.Start();
        }
    }

    internal void DocumentThumbnail_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DocumentPreviewItem item })
            return;
        var data = BuildPreviewData();
        var inputs = PreviewInputs(data, item.Type);
        if (!_renderedInputs.TryGetValue(item.Type, out var current) || current != inputs)
            ApplyPreview(item, inputs, RenderPreview(data, item.Type));
        if (_previewWindows.TryGetValue(item.Type, out var existing))
        {
            existing.Activate();
            return;
        }

        var popup = new DocumentPreviewWindow(item)
        {
            Owner = Context.Window
        };
        _previewWindows[item.Type] = popup;
        popup.Closed += (_, _) => _previewWindows.Remove(item.Type);
        popup.Show();
    }
}
