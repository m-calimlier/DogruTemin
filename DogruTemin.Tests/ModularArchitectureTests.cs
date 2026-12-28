using DogruTemin.Wpf.Features;
using Xunit;
namespace DogruTemin.Tests;
public sealed class ModularArchitectureTests
{
    [Fact]
    public void SharedOperationsUseContractsAndEditorFieldsStayPrivate()
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        foreach (var name in new[] { "Workspace", "Navigation", "OfferEditor" })
            Assert.True(typeof(WorkspaceContext).GetProperty(name, flags)!.PropertyType.IsInterface);

        var assembly = typeof(WorkspaceContext).Assembly;
        foreach (var name in new[] { "Offers.OffersModule", "Catalog.CatalogModule" })
        {
            var type = assembly.GetType("DogruTemin.Wpf.Features." + name)!;
            var fields = type.GetFields(flags).Where(field => field.Name.StartsWith("_", StringComparison.Ordinal)).ToArray();
            Assert.NotEmpty(fields);
            Assert.All(fields, field => Assert.True(field.IsPrivate));
        }
    }

    [Fact]
    public void EveryFeatureHasItsOwnControllerAndDoesNotInheritTheWindow()
    {
        var types = typeof(WorkspaceContext).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(FeatureModule).IsAssignableFrom(t)).ToArray();
        Assert.Equal(9, types.Length);
        Assert.All(types, t => Assert.False(typeof(System.Windows.Window).IsAssignableFrom(t)));
        Assert.All(types, t => Assert.DoesNotContain(t.GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance), f => f.FieldType == typeof(DogruTemin.Wpf.MainWindow)));
    }
}
