using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Catalog;
public partial class ProductsPage : UserControl
{
    public ProductsPage() => InitializeComponent();
    private void AddOrUpdateProduct_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.AddOrUpdateProduct_Click(sender, e);
    private void AnyGlobalField_TextChanged(object sender, TextChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.AnyGlobalField_TextChanged(sender, e);
    private void ApprovalNoBox_LostFocus(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.ApprovalNoBox_LostFocus(sender, e);
    private void ProductDelete_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.ProductDelete_Click(sender, e);
    private void ProductEdit_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.ProductEdit_Click(sender, e);
    private void TransientProductEditor_SelectionChanged(object sender, SelectionChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.TransientProductEditor_SelectionChanged(sender, e);
    private void TransientProductEditor_TextChanged(object sender, TextChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.TransientProductEditor_TextChanged(sender, e);
}
