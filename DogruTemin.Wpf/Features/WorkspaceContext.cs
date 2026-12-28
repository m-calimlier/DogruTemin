using System.Windows.Input;
using System.Windows.Controls;
using System.ComponentModel;
using DogruTemin.Core.Services;
using DogruTemin.Core.Modules.Session;
using DogruTemin.Core.Modules.Records;
using DogruTemin.Core.Modules.Archive;
using DogruTemin.Wpf.Services;
using System.Windows;
using DogruTemin.Wpf.Features.Contracts;

namespace DogruTemin.Wpf.Features;
internal sealed partial class WorkspaceContext
{
    internal Window Window { get; }
    internal WorkspaceState State { get; } = new();
    internal ProcurementSession Session { get; } = new();
    internal StorageService Storage { get; }
    internal ProcurementWorkflow Records { get; }
    internal ArchiveWorkflow ArchiveWorkflow { get; }
    internal ArchiveQueryService ArchiveQuery { get; }
    internal ApplicationSafetyService SafetyService { get; }
    internal IReadOnlyList<FeatureModule> Modules { get; }
    internal Shell.ShellModule Shell { get; }
    internal IWorkspaceOperations Workspace { get; }
    internal IWorkspaceNavigation Navigation => Shell;
    internal IOfferEditor OfferEditor => Offers;
    internal Catalog.CatalogModule Catalog { get; }
    internal Offers.OffersModule Offers { get; }
    internal Documents.DocumentsModule Documents { get; }
    internal Archive.ArchiveModule Archive { get; }
    internal Institution.InstitutionModule Institution { get; }
    internal Statistics.StatisticsModule Statistics { get; }
    internal Safety.SafetyModule Safety { get; }

    internal WorkspaceContext(Window window, StorageService storage)
    {
        Window = window ?? throw new ArgumentNullException(nameof(window));
        Storage = storage ?? throw new ArgumentNullException(nameof(storage));
        Records = new(storage);
        ArchiveWorkflow = new(storage);
        ArchiveQuery = new(storage);
        SafetyService = new(storage);
        Shell = new(this);
        var workspaceModule = new Workspace.WorkspaceModule(this);
        Workspace = workspaceModule;
        Catalog = new(this);
        Offers = new(this);
        Documents = new(this);
        Archive = new(this);
        Institution = new(this);
        Statistics = new(this);
        Safety = new(this);
        Modules = new FeatureModule[]
        {
            Shell,
            workspaceModule,
            Catalog,
            Offers,
            Documents,
            Archive,
            Institution,
            Statistics,
            Safety
        };
    }

    private readonly Dictionary<string, object> _elements = new(StringComparer.Ordinal);
    internal object? FindName(string name)
    {
        if (_elements.TryGetValue(name, out var cached))
            return cached;
        var element = WorkspaceElements.Find(Window, name);
        if (element is not null)
            _elements[name] = element;
        return element;
    }

    internal T View<T>(string name)
        where T : class => (T)FindName(name)!;
}
