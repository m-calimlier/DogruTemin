using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using DogruTemin.Core.Services;
using DogruTemin.Wpf;

namespace DogruTemin.Tests;

[CollectionDefinition("WPF navigation", DisableParallelization = true)]
public sealed class WpfNavigationGroup;

[Collection("WPF navigation")]
public sealed class OfferNavigationTests
{
    [Fact]
    public void FirmOffersNavigationSelectsExistingFirmAndLoadsProductRows()
    {
        Exception? failure = null;
        var tempRoot = Path.Combine(Path.GetTempPath(), "DogruTemin_OfferNavigation_" + Guid.NewGuid().ToString("N"));
        var thread = new Thread(() =>
        {
            App? app = null;
            MainWindow? window = null;
            try
            {
                app = new App();
                app.InitializeComponent();
                var startup = typeof(App).GetMethod("Application_Startup", BindingFlags.Instance | BindingFlags.NonPublic)!;
                app.Startup -= startup.CreateDelegate<StartupEventHandler>(app);
                var storage = new StorageService(tempRoot);
                window = new MainWindow(storage);
                window.Show();
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                AtlasThemeAcceptance.Review(window);
                var firm = new DogruTemin.Wpf.Models.Firm { Id = "firm-1", Name = "Örnek Firma" };
                window.Firms.Add(firm);
                window.Products.Add(new DogruTemin.Wpf.Models.ProductItem { Id = "product-1", No = 1, Name = "Örnek Ürün", Quantity = "1", Unit = "Adet" });


                WorkspaceTestDriver.Invoke(window, "NavFirmsOffers_Click", new object[] { window, new RoutedEventArgs() });


                var selector = Assert.IsType<ComboBox>(window.FindName("OfferFirmSelector"));
                Assert.Same(firm, selector.SelectedItem);
                var itemTemplate = Assert.IsType<DataTemplate>(selector.ItemTemplate);
                var itemText = Assert.IsType<TextBlock>(itemTemplate.LoadContent());
                Assert.Equal("Name", System.Windows.Data.BindingOperations.GetBinding(itemText, TextBlock.TextProperty)?.Path.Path);
                Assert.Single(window.OfferRows);
                Assert.Equal("Örnek Ürün", window.OfferRows[0].ProductName);
                VerifyTenProductSaveAndResponsiveArchive(window, storage);
                PanelReviewAcceptance.Review(window);
                VerifyLiveDocumentPreviews(window);
                VerifyArchiveEditAndMonthlyDistribution(window, storage);
                VerifyPageActionsReachTheirOwningModules(window);
                VerifyArchiveResetsToSavedDefaults(window, storage);
                VerifyFinalArchiveIncludesPendingPanelEdits(window, storage);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                if (window is not null)
                {
                    window.Features.State.CloseApproved = true;
                    window.Close();
                }
                app?.Shutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        try
        {
            if (failure is not null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static void ClickArchive(MainWindow window)
    {
        WorkspaceTestDriver.Invoke(window, "ShowView", new object[] { "Output" });
        var button = Assert.IsType<Button>(window.FindName("ArchiveOperationButton"));
        Assert.True(button.IsEnabled);
        var dialogVerified = false;
        Exception? dialogFailure = null;
        var inspectDialog = window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            var dialog = window.OwnedWindows.OfType<ArchiveCompletedWindow>().SingleOrDefault();
            try
            {
                Assert.NotNull(dialog);
                Assert.Equal(WindowStyle.None, dialog.WindowStyle);
                Assert.Contains(UiTree.Descendants<TextBlock>(dialog).SelectMany(text => text.Inlines.OfType<System.Windows.Documents.Run>()),
                    run => run.Text == "İşlem Arşivi");
                var confirm = Assert.IsType<Button>(dialog.FindName("ConfirmButton"));
                Assert.Equal("Tamam", confirm.Content);
                Assert.True(confirm.IsDefault);
                if (Environment.GetEnvironmentVariable("DOGRU_TEMIN_PANEL_AUDIT") is { Length: > 0 } folder)
                {
                    var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)dialog.ActualWidth,
                        (int)dialog.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(dialog);
                    var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                    using var stream = File.Create(Path.Combine(folder, "ArchiveCompleted.png"));
                    encoder.Save(stream);
                }
                confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.False(dialog.IsVisible);
                dialogVerified = true;
            }
            catch (Exception ex)
            {
                dialogFailure = ex;
                if (dialog?.IsVisible == true)
                    dialog.Close();
            }
        }));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        inspectDialog.Abort();
        if (dialogFailure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(dialogFailure).Throw();
        Assert.True(dialogVerified);
        Assert.False(button.IsEnabled);
        Assert.Null(window.FindName("EditArchivedOperationButton"));
    }

    private static void VerifyFinalArchiveIncludesPendingPanelEdits(MainWindow window, StorageService storage)
    {
        void Invoke(string name, params object[] args) => WorkspaceTestDriver.Invoke(window, name, args);
        TextBox Box(string name) => Assert.IsType<TextBox>(window.FindName(name));
        Box("JobTitleBox").Text = "Ortak işlem kaydı";
        Box("ProductNameBox").Text = "Kâğıt";
        Invoke("NavFirmsOffers_Click", window, new RoutedEventArgs());
        Box("FirmNameBox").Text = "Telefon Deneme Firması";
        Box("PhoneBox").Text = "(312) 123-45-67";
        Invoke("ShowView", "Dates");
        var delivery = new DateTime(2026, 8, 21);
        Assert.IsType<LargeDatePicker>(window.FindName("DeliveryDatePicker")).SelectedDate = delivery;
        var archivedCount = storage.ListRecords().Count;
        ClickArchive(window);
        Assert.False(window.Session.HasUnsavedWork);
        Assert.Empty(window.Session.RecordId);
        Assert.Null(storage.Load(out _));
        Assert.Empty(Box("JobTitleBox").Text);
        Assert.Empty(Box("FirmNameBox").Text);
        Assert.Null(Assert.IsType<LargeDatePicker>(window.FindName("DeliveryDatePicker")).SelectedDate);
        var saved = storage.ListRecords().Single(item => item.JobTitle == "Ortak işlem kaydı");
        Assert.Equal(archivedCount + 1, storage.ListRecords().Count);
        Assert.Equal("Kâğıt", Assert.Single(saved.Products).Name);
        Assert.Equal("03121234567", Assert.Single(saved.Firms).Phone);
        Assert.Equal(delivery, saved.Dates.DeliveryDate);

        saved.Firms[0].Phone = "0003121234567";
        storage.Save(saved, false);
        for (var pass = 0; pass < 2; pass++)
        {
            Invoke("ShowView", "Archive");
            var record = window.ArchiveRecords.Single(row => row.RecordId == saved.RecordId);
            Invoke("ArchiveRowEdit_Click", new Button { DataContext = record }, new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(saved.RecordId, window.Session.RecordId);
            Invoke("NavFirmsOffers_Click", window, new RoutedEventArgs());
            Invoke("BeginEditFirm", Assert.Single(window.Firms));
            Assert.Equal("3121234567", Box("PhoneBox").Text);
            Box("ContactNameBox").Text = $"Yetkili {pass}";
            Box("OfferTaxOfficeBox").Text = $"Vergi Dairesi {pass}";
            Assert.Single(window.OfferRows).FinalPrice = "19,53";
            ClickArchive(window);
            Assert.False(window.Session.HasUnsavedWork);
            var edited = Assert.Single(storage.LoadRecord(saved.RecordId, out _)!.Firms);
            Assert.Equal("03121234567", edited.Phone);
            Assert.Equal($"Yetkili {pass}", edited.ContactName);
            Assert.Equal($"Vergi Dairesi {pass}", edited.TaxOffice);
            Assert.Equal(19.53m, Assert.Single(edited.Offers).FinalUnitPrice);
            Assert.Equal(archivedCount + 1, storage.ListRecords().Count);
        }
    }

    private static void VerifyArchiveResetsToSavedDefaults(MainWindow window, StorageService storage)
    {
        var state = window.Features.State;
        TextBox Box(string name) => Assert.IsType<TextBox>(window.FindName(name));
        Box("InstitutionTopAuthorityBox").Text = "Kayıtlı Üst Kurum";
        Box("InstitutionFullNameBox").Text = "Kayıtlı Kurum";
        Box("InstitutionProvinceBox").Text = "Ankara";
        Box("InstitutionPhoneBox").Text = "03121234567";
        Box("InstitutionEmailBox").Text = "kurum@example.org";
        Box("AuthorizedNameBox").Text = "Kayıtlı Yetkili";
        Box("ApprovalSubmittedByNameBox").Text = "Kayıtlı Hazırlayan";
        if (state.InspectionCommission.Count == 0)
            state.InspectionCommission.Add(new DogruTemin.Wpf.Models.CommissionMember { No = 1 });
        if (state.MarketCommission.Count == 0)
            state.MarketCommission.Add(new DogruTemin.Wpf.Models.CommissionMember { No = 1 });
        state.InspectionCommission[0].Name = "Muayene Üyesi";
        state.MarketCommission[0].Name = "Piyasa Üyesi";
        WorkspaceTestDriver.Invoke(window, "SaveApplicationSettings_Click", new object[] { window, new RoutedEventArgs() });
        Assert.Equal("Piyasa Üyesi", storage.LoadSettings().DefaultMarketCommission[0].Name);
        Assert.Equal("Kayıtlı Kurum", storage.LoadSettings().Institution.FullName);

        var archivedCount = storage.ListRecords().Count;
        Box("JobTitleBox").Text = "Varsayılan komisyon denemesi";
        Box("InstitutionFullNameBox").Text = "Bu işleme özel kurum";
        state.MarketCommission[0].Name = "Bu işleme özel üye";
        ClickArchive(window);

        Assert.Empty(window.Products);
        Assert.Empty(window.Firms);
        Assert.Null(window.Session.LastOutput);
        Assert.Equal(archivedCount + 1, storage.ListRecords().Count);
        Assert.Equal("Muayene Üyesi", state.InspectionCommission[0].Name);
        Assert.Equal("Piyasa Üyesi", state.MarketCommission[0].Name);
        Assert.Equal("Kayıtlı Üst Kurum", Box("InstitutionTopAuthorityBox").Text);
        Assert.Equal("Kayıtlı Kurum", Box("InstitutionFullNameBox").Text);
        Assert.Equal("Ankara", Box("InstitutionProvinceBox").Text);
        Assert.Equal("03121234567", Box("InstitutionPhoneBox").Text);
        Assert.Equal("kurum@example.org", Box("InstitutionEmailBox").Text);
        Assert.Equal("Kayıtlı Yetkili", Box("AuthorizedNameBox").Text);
        Assert.Equal("Kayıtlı Hazırlayan", Box("ApprovalSubmittedByNameBox").Text);
        Assert.Equal("Kayıtlı Kurum", storage.LoadSettings().Institution.FullName);
        Assert.Equal("Bu işleme özel kurum", storage.ListRecords().Single(item => item.JobTitle == "Varsayılan komisyon denemesi").Institution.FullName);
    }

    private static void VerifyPageActionsReachTheirOwningModules(MainWindow window)
    {
        Assert.Equal(9, window.Features.Modules.Count);
        Assert.Equal(9, window.Features.Modules.Select(module => module.GetType()).Distinct().Count());
        var box = Assert.IsType<TextBox>(window.FindName("ProductNameBox"));
        var previous = box.Text;
        var dirty = window.Session.ProductEditorDirty;
        box.Text = "Modül olay yönlendirme denemesi";
        Assert.True(window.Session.ProductEditorDirty); // The UserControl routes TextChanged to Catalog.
        box.Text = previous;
        window.Session.ProductEditorDirty = dirty;
        WorkspaceTestDriver.Invoke(window, "RefreshSaveStatusVisual", null);
    }

    private static void VerifyLiveDocumentPreviews(MainWindow window)
    {
        void Invoke(string name, params object[] args) => WorkspaceTestDriver.Invoke(window, name, args);
        Assert.Null(window.FindName("ControlView"));
        Assert.Null(window.FindName("NavControl"));
        var submenu = (StackPanel)window.FindName("DataEntrySubmenu");
        var archive = (Button)window.FindName("NavArchive");
        Assert.Same(submenu, archive.Parent);
        var outputIndex = submenu.Children.OfType<Button>().ToList().FindIndex(button =>
            UiTree.Descendants<TextBlock>(button).Any(text => text.Text == "ÇIKTILAR"));
        Assert.Same(archive, submenu.Children[outputIndex + 1]);

        Invoke("ShowView", "Output");
        var output = Assert.IsType<Grid>(window.FindName("OutputView"));
        var cards = output.Children.OfType<HeaderedContentControl>().ToArray();
        Assert.Equal(2, cards.Length);
        foreach (var width in new[] { 1024d, 1920d })
        {
            window.Width = width;
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => {}, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var left = cards[0].TransformToAncestor(output).TransformBounds(new Rect(cards[0].RenderSize));
            var right = cards[1].TransformToAncestor(output).TransformBounds(new Rect(cards[1].RenderSize));
            Assert.InRange(Math.Abs(left.Top - right.Top), 0, 1);
            Assert.True(right.Left >= left.Right + 15,
                $"Output cards must stay side by side at actual viewport {window.ActualWidth}.");
        }
        var last = window.Products.Last();
        window.Products.Remove(last);
        Invoke("RefreshDocumentPreviews");
        Assert.Equal(2, window.PreparationPreviews.Count);
        Assert.Equal(4, window.FinalPreviews.Count);
        Assert.All(window.PreparationPreviews.Concat(window.FinalPreviews), preview => Assert.NotNull(preview.Image));
        var preview = window.PreparationPreviews[0];
        Invoke("DocumentThumbnail_Click", new Button { Tag = preview }, new RoutedEventArgs());
        var popup = Assert.Single(window.OwnedWindows.OfType<DocumentPreviewWindow>());
        Assert.Same(preview, popup.DataContext);
        byte[] Pixels(System.Windows.Media.ImageSource image)
        {
            var bitmap = (System.Windows.Media.Imaging.BitmapSource)image;
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            return pixels;
        }
        var before = Pixels(preview.Image!);
        window.Products.Add(last);
        Invoke("RefreshDocumentPreviews");
        Assert.False(before.SequenceEqual(Pixels(preview.Image!)), "Yeni ürün minyatürde görünmüyor.");
        popup.UpdateLayout();
        Assert.Same(preview.Image, Assert.Single(UiTree.Descendants<Image>(popup)).Source);
        var data = (DogruTemin.Core.Models.ProcurementData)WorkspaceTestDriver.Invoke(window, "BuildPreviewData", null)!;
        Assert.Equal(10, data.Products.Count);
        var preparationImage = preview.Image;
        var inspection = window.FinalPreviews.Single(item => item.Type == DogruTemin.Core.Models.OutputDocumentType.InspectionAcceptanceReport);
        var inspectionImage = inspection.Image;
        var delivery = Assert.IsType<LargeDatePicker>(window.FindName("DeliveryDatePicker"));
        window.Features.State.SuppressDirtyTracking = true;
        try { delivery.SelectedDate = (delivery.SelectedDate ?? DateTime.Today).AddDays(1); }
        finally { window.Features.State.SuppressDirtyTracking = false; }
        window.Features.Documents.InvalidateDocumentPreviews();
        var renderFrame = new System.Windows.Threading.DispatcherFrame();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var renderCheck = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(75)
        };
        renderCheck.Tick += (_, _) =>
        {
            if (!ReferenceEquals(inspectionImage, inspection.Image) || DateTime.UtcNow >= deadline)
                renderFrame.Continue = false;
        };
        renderCheck.Start();
        try { System.Windows.Threading.Dispatcher.PushFrame(renderFrame); }
        finally { renderCheck.Stop(); }
        Assert.NotNull(inspection.Image);
        Assert.NotSame(inspectionImage, inspection.Image);
        Assert.Same(preparationImage, preview.Image);
        popup.Close();
        var grid = (DataGrid)window.FindName("ProductGrid");
        Assert.Equal(DataGridGridLinesVisibility.All, grid.GridLinesVisibility);
        Assert.All(grid.Columns.OfType<DataGridTextColumn>(), column =>
        {
            var text = new TextBlock { Style = column.ElementStyle };
            Assert.Equal(TextAlignment.Center, text.TextAlignment);
        });
    }

    private static void VerifyArchiveEditAndMonthlyDistribution(MainWindow window, StorageService storage)
    {
        void Invoke(string name, params object[] args) => WorkspaceTestDriver.Invoke(window, name, args);
        Assert.Empty(UiTree.Descendants<Button>((DependencyObject)window.FindName("HomeView")));
        Invoke("SetSavedStatus", DateTime.Now);
        Invoke("RefreshArchiveRecords");
        var record = Assert.Single(window.ArchiveRecords);
        Invoke("ArchiveRowEdit_Click", new Button { DataContext = record }, new RoutedEventArgs(Button.ClickEvent));
        var job = (TextBox)window.FindName("JobTitleBox");
        job.Text += " • Arşiv düzenleme testi";
        var editedTitle = job.Text;
        ClickArchive(window);
        Assert.Empty(job.Text);
        Assert.Equal(editedTitle, storage.LoadRecord(record.RecordId, out _)!.JobTitle);
        Assert.Equal(editedTitle, Assert.Single(window.ArchiveRecords).JobTitle);
        Invoke("ShowView", "Archive");
        var grid = (DataGrid)window.FindName("ArchiveGrid");
        grid.SelectedIndex = 0;
        grid.ScrollIntoView(grid.SelectedItem);
        ((TextBox)window.FindName("ArchiveSearchBox")).Focus();
        window.UpdateLayout();
        var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(0);
        Assert.All(UiTree.Descendants<DataGridCell>(row), cell =>
        {
            if (cell.Background is System.Windows.Media.SolidColorBrush brush)
                Assert.True(brush.Color.R < 180 || brush.Color.A == 0, "Seçili arşiv hücresi beyaz olmamalı.");
        });
        foreach (var month in new[] { 1, 1, 2 })
        {
            var data = ProcurementBoundaryTests.Scenario(1);
            data.Dates.ApprovalDate = new DateTime(2026, month, 15);
            storage.Save(data, false);
        }
        Invoke("RefreshStatisticsYears");
        ((ComboBox)window.FindName("StatisticsYearBox")).SelectedItem = "2026";
        Invoke("RefreshStatistics");
        Assert.Equal(2, ((Canvas)window.FindName("StatisticsDonutChart")).Children.Count);
        Assert.Equal("3", ((TextBlock)window.FindName("StatisticsDonutTotalText")).Text);
        Assert.Equal(2, ((System.Windows.Controls.WrapPanel)window.FindName("StatisticsDonutLegendPanel")).Children.Count);
    }

    private static void VerifyTenProductSaveAndResponsiveArchive(MainWindow window, StorageService storage)
    {
        void Invoke(string name, params object[] arguments) => WorkspaceTestDriver.Invoke(window, name, arguments);
        var data = ProcurementBoundaryTests.Scenario(10);
        foreach (var offer in data.Firms[0].Offers) { offer.ApproximateUnitPrice = 19.53m; offer.FinalUnitPrice = 19.53m; }
        storage.Save(data);
        window.Features.State.SuppressDirtyTracking = true;
        Invoke("ApplyDataToUi", data);
        window.Session.BeginArchiveEdit(data.RecordId);
        window.Features.State.SuppressDirtyTracking = false;
        Invoke("SetSavedStatus", data.LastSavedAt!);
        Invoke("NavFirmsOffers_Click", window, new RoutedEventArgs());
        Assert.Equal(10, window.OfferRows.Count);
        Assert.Equal("10 / 10 ürün", ((TextBlock)window.FindName("ProductCountText")).Text);
        Assert.Equal("19,53", window.OfferRows[0].FinalPrice);
        window.OfferRows[0].FinalPrice = "20,5300";
        Invoke("SaveOffer_Click", window, new RoutedEventArgs());
        Assert.Equal(19.53m, storage.LoadRecord(data.RecordId, out _)!.Firms[0].Offers[0].FinalUnitPrice);
        Assert.Equal(20.53m, storage.Load(out _)!.Firms[0].Offers[0].FinalUnitPrice);
        Assert.Equal("20,53", window.OfferRows[0].FinalPrice);
        var status = (TextBlock)window.FindName("OfferEditorStatusTitle");
        var flags = $"Record={window.Session.RecordDirty}; Offer={window.Session.OfferEditorDirty}; Firm={window.Session.FirmEditorDirty}; Product={window.Session.ProductEditorDirty}";
        Assert.True(status.Text == "TEKLİF TASLAĞA KAYDEDİLDİ", status.Text + " " + flags + " status=" + ((TextBlock)window.FindName("SaveStatusText")).Text);
        Invoke("RefreshArchiveRecords");
        Invoke("ShowView", "Archive");
        var grid = (DataGrid)window.FindName("ArchiveGrid");
        Assert.Equal(10, window.ArchiveRecords.Single().ProductCount);
        Assert.Contains(grid.Columns, c => (string)c.Header == "İŞLEMLER");
        var amountColumn = grid.Columns.Single(c => (string)c.Header == "NİHAİ TUTAR");
        var sortingRows = new System.Collections.ObjectModel.ObservableCollection<DogruTemin.Wpf.Models.ArchiveRecordRow>
        {
            new() { RecordId = "ten", FinalTotal = "10,00 TL", FinalTotalValue = 10m },
            new() { RecordId = "two", FinalTotal = "2,00 TL", FinalTotalValue = 2m }
        };
        var sortingView = System.Windows.Data.CollectionViewSource.GetDefaultView(sortingRows);
        sortingView.SortDescriptions.Add(new System.ComponentModel.SortDescription(amountColumn.SortMemberPath, System.ComponentModel.ListSortDirection.Ascending));
        Assert.Equal("two", sortingView.Cast<DogruTemin.Wpf.Models.ArchiveRecordRow>().First().RecordId);
        foreach (var size in new[] { new Size(1024, 600), new Size(1280, 720), new Size(1366, 768), new Size(1920, 1080) })
        {
            window.Width = size.Width;
            window.Height = size.Height;
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Assert.True(grid.ActualHeight > 0, $"Arşiv tablosu görünmüyor: {size}; height={grid.ActualHeight}; window={window.ActualWidth}x{window.ActualHeight}");
            var template = (DataGridTemplateColumn)grid.Columns.Last();
            var buttons = Assert.IsType<StackPanel>(template.CellTemplate.LoadContent()).Children.OfType<Button>().ToList();
            Assert.Equal(3, buttons.Count);
            grid.ScrollIntoView(grid.Items[0], template);
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
            var actionContent = template.GetCellContent(grid.Items[0]);
            Assert.NotNull(actionContent);
            var actionPanel = actionContent as StackPanel ?? UiTree.Descendants<StackPanel>(actionContent).First();
            var needed = actionPanel.Children.OfType<Button>().Sum(button => button.ActualWidth + button.Margin.Left + button.Margin.Right);
            Assert.True(needed <= actionContent.ActualWidth + 1, $"Satır işlemleri sığmıyor: {needed} / {actionContent.ActualWidth}; column={template.ActualWidth}; grid={grid.ActualWidth}x{grid.ActualHeight}; size={size}");
            foreach (var button in actionPanel.Children.OfType<Button>())
            {
                FrameworkElement caption = UiTree.Descendants<TextBlock>(button).FirstOrDefault()
                    ?? (FrameworkElement)UiTree.Descendants<System.Windows.Shapes.Path>(button).Single();
                var bounds = caption.TransformToAncestor(button).TransformBounds(new Rect(caption.RenderSize));
                Assert.True(bounds.Left >= 0 && bounds.Right <= button.ActualWidth + 1, $"Düğme yazısı kesiliyor: {button.Content}");
            }
            var root = (FrameworkElement)window.Content;
            Assert.True(root.ActualWidth <= window.ActualWidth + 1, $"Kök yerleşim pencereye sığmıyor: {root.ActualWidth} / {window.ActualWidth}");
            var acceptance = Environment.GetEnvironmentVariable("DOGRU_TEMIN_ACCEPTANCE_DIR");
            if (!string.IsNullOrWhiteSpace(acceptance))
            {
                Directory.CreateDirectory(acceptance);
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(window);
                var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using var stream = File.Create(Path.Combine(acceptance, $"archive-{size.Width}x{size.Height}.png"));
                png.Save(stream);
                var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(window);
                File.WriteAllText(Path.Combine(acceptance, "native-dpi.txt"), $"Actual WPF scale: {dpi.DpiScaleX * 100:0}% x {dpi.DpiScaleY * 100:0}%; viewport sizes are window tests, not OS DPI changes.");
            }
        }
        var previewFolder = Environment.GetEnvironmentVariable("DOGRU_TEMIN_ACCEPTANCE_DIR");
        if (!string.IsNullOrWhiteSpace(previewFolder))
        {
            Invoke("ShowView", "Home");
            window.Width = 1366; window.Height = 768;
            window.UpdateLayout();
            var image = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            image.Render(window);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
            using var file = File.Create(Path.Combine(previewFolder, "home-cards-1366x768.png"));
            encoder.Save(file);
        }
    }
}
