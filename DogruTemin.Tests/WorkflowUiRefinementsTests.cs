using System.Xml.Linq;
using DogruTemin.Core.Models;

namespace DogruTemin.Tests;

public sealed class WorkflowUiRefinementsTests
{
    [Fact]
    public void FirmPhoneConversionsUseOneFixedNationalZero()
    {
        Assert.Equal("3121234567", global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForEntry("03121234567"));
        Assert.Equal("03121234567", global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForStorage("3121234567"));
        Assert.Equal(string.Empty, global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForStorage(""));
        Assert.Equal("3121234567", global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForEntry(global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForStorage("3121234567")));
    }

    [Theory]
    [InlineData("03121234567")]
    [InlineData("00 (312) 123-45-67")]
    [InlineData("0003121234567")]
    public void FirmPhoneSurvivesRepeatedRecordAndEditorConversions(string previousPhone)
    {
        for (var pass = 0; pass < 3; pass++)
        {
            var entry = global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForEntry(previousPhone);
            Assert.Equal("3121234567", entry);
            var firmPhone = global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForStorage(entry);
            previousPhone = global::DogruTemin.Wpf.Features.Catalog.CatalogModule.PhoneForStorage(firmPhone);
            Assert.Equal("03121234567", previousPhone);
        }
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("312123456", false)]
    [InlineData("3121234567", true)]
    [InlineData("(312) 123-45-67", true)]
    [InlineData("31212345678", false)]
    [InlineData("abcdefghij", false)]
    [InlineData("03121234567", false)]
    public void FirmPhoneEntryRequiresExactlyTenDigitsWhenPresent(string input, bool expected) =>
        Assert.Equal(expected, global::DogruTemin.Wpf.Features.Catalog.CatalogModule.IsValidPhoneEntry(input));

    [Fact]
    public void CommissionApprovalDateMovesToDatesWhileNumberStaysWithCommission()
    {
        var document = LoadMainWindowXaml();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var fields = document.Descendants().Where(element =>
            (string?)element.Attribute(x + "Name") is "AssignmentDatePicker" or "AssignmentNoBox").ToArray();

        Assert.Equal(2, fields.Length);
        foreach (var field in fields)
        {
            var view = (string?)field.Attribute(x + "Name") == "AssignmentDatePicker" ? "DatesView" : "InstitutionView";
            Assert.Contains(field.Ancestors(), ancestor => (string?)ancestor.Attribute(x + "Name") == view);
            Assert.DoesNotContain(field.Ancestors(), ancestor => (string?)ancestor.Attribute(x + "Name") == "GeneralView");
        }

        Assert.Contains(document.Descendants().Where(element => element.Name.LocalName == "TextBlock"),
            element => (string?)element.Attribute("Text") == "Komisyon Onay Sayısı");
    }

    [Fact]
    public void FormPanelsAllowScrollingWhenNeededAndDatesShowApprovalDateReference()
    {
        var document = LoadMainWindowXaml();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var approvalView = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "ApprovalDocumentView");
        Assert.Equal("Auto", (string?)approvalView.Attribute("VerticalScrollBarVisibility"));
        var generalView = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "GeneralView");
        Assert.Equal("Auto", (string?)generalView.Attribute("VerticalScrollBarVisibility"));
        Assert.Contains(document.Descendants(), element => (string?)element.Attribute(x + "Name") == "ApprovalDateReferenceText");
        Assert.DoesNotContain(document.Descendants(), element => (string?)element.Attribute("Click") == "SaveDates_Click");
        Assert.DoesNotContain(document.Descendants(), element =>
            (string?)element.Attribute(x + "Name") is "SaveOperationButton" or "NewOperationButton");
    }

    [Fact]
    public void FirmAndOfferPanelsStretchToTheirSharedRow()
    {
        var document = LoadMainWindowXaml();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        foreach (var name in new[] { "FirmsView", "OffersView" })
        {
            var panel = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == name);
            Assert.Equal("Stretch", (string?)panel.Attribute("VerticalAlignment"));
        }
    }

    [Fact]
    public void DraftSaveUsesExistingChronologyWarnings()
    {
        var valid = new ProcessDates
        {
            AssignmentDate = new DateTime(2026, 1, 1),
            CostCalculationDate = new DateTime(2026, 1, 2),
            ApprovalDocumentDate = new DateTime(2026, 1, 3),
            MarketReportDate = new DateTime(2026, 1, 4),
            InspectionReportDate = new DateTime(2026, 1, 4)
        };
        Assert.Empty(DogruTemin.Core.Services.ValidationService.DateLogicWarnings(new ProcurementData { Dates = valid }));
        Assert.Empty(DogruTemin.Core.Services.ValidationService.DateLogicWarnings(new ProcurementData()));

        valid.ApprovalDocumentDate = valid.CostCalculationDate;
        Assert.NotEmpty(DogruTemin.Core.Services.ValidationService.DateLogicWarnings(new ProcurementData { Dates = valid }));
    }

    [Fact]
    public void OutputGroupsContainAllSixDocumentsWithoutSelection()
    {
        Assert.Equal(2, global::DogruTemin.Wpf.Services.SavedDocumentService.PreparationDocumentTypes.Count);
        Assert.Equal(4, global::DogruTemin.Wpf.Services.SavedDocumentService.FinalDocumentTypes.Count);
    }
    [Fact]
    public void ComboBoxToggleCoversTheWholeControlSurface()
    {
        var app = XDocument.Load(Path.Combine(FindRepositoryRoot(), "DogruTemin.Wpf", "Features", "Shell", "Themes", "ApplicationTheme.xaml"));
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var toggle = app.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "DropDownToggle");
        Assert.Equal("Stretch", (string?)toggle.Attribute("HorizontalAlignment"));
    }

    [Fact]
    public void InstitutionSaveButtonFitsItsCaption()
    {
        var document = LoadMainWindowXaml();
        var button = document.Descendants().Single(element => (string?)element.Attribute("Content") == "YENİ İŞLEMLER İÇİN KAYDET");
        Assert.Null(button.Attribute("Width"));
        Assert.True(double.Parse((string)button.Attribute("MinWidth")!, System.Globalization.CultureInfo.InvariantCulture) >= 240);
    }

    [Fact]
    public void ApprovalDateReferenceIsProminentAndAboveDateCard()
    {
        var document = LoadMainWindowXaml();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var datesView = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "DatesView");
        var children = datesView.Elements().ToList();
        var referenceIndex = children.FindIndex(element => element.Descendants().Any(descendant => (string?)descendant.Attribute(x + "Name") == "ApprovalDateReferenceText"));
        var dateCardIndex = children.FindIndex(element => (string?)element.Attribute("Style") == "{StaticResource PremiumPanel}");
        Assert.InRange(referenceIndex, 0, dateCardIndex - 1);

        var reference = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "ApprovalDateReferenceText");
        Assert.Equal("15", (string?)reference.Attribute("FontSize"));
        Assert.Equal("SemiBold", (string?)reference.Attribute("FontWeight"));
    }

    [Fact]
    public void OutputGroupsHaveTwoPdfActionsAndNoSelectionOrStatusCard()
    {
        var document = LoadMainWindowXaml();
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var output = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "OutputView");
        Assert.Equal(2, output.Descendants().Count(element => (string?)element.Attribute("Click") == "OutputGroupPdf_Click"));
        var footer = document.Descendants().Single(element => (string?)element.Attribute(x + "Name") == "OutputArchiveBar");
        Assert.Single(footer.Descendants(), element => (string?)element.Attribute("Click") == "ArchiveOperation_Click");
        Assert.DoesNotContain(footer.Descendants(), element => (string?)element.Attribute("Content") == "Düzenle");
        Assert.DoesNotContain(output.Descendants(), element => element.Name.LocalName == "CheckBox");
        Assert.DoesNotContain(output.Descendants(), element => (string?)element.Attribute(x + "Name") == "OutputReadinessBar");
        Assert.Equal("Auto", (string?)document.Descendants().Single(element => (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Name") == "DocumentsDatesView").Attribute("VerticalScrollBarVisibility"));
    }

    private static XDocument LoadMainWindowXaml()
    {
        var root = FindRepositoryRoot();
        var shell = XDocument.Load(Path.Combine(root, "DogruTemin.Wpf", "MainWindow.xaml"));
        foreach (var page in Directory.GetFiles(Path.Combine(root, "DogruTemin.Wpf", "Features"), "*Page.xaml", SearchOption.AllDirectories))
            shell.Root!.Add(XDocument.Load(page).Root!.Elements().Select(element => new XElement(element)));
        return shell;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DogruTemin.Wpf", "MainWindow.xaml"))) return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root from the test output directory.");
    }
}
