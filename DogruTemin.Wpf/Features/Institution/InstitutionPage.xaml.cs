using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Institution;
public partial class InstitutionPage : UserControl
{
    public InstitutionPage() => InitializeComponent();
    private void AnyGlobalField_TextChanged(object sender, TextChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.AnyGlobalField_TextChanged(sender, e);
    private void CommissionGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e) => WorkspaceActionRouter.Find(this)?.Institution.CommissionGrid_CellEditEnding(sender, e);
    private void CommissionTitle_SelectionChanged(object sender, SelectionChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Institution.CommissionTitle_SelectionChanged(sender, e);
    private void SaveApplicationSettings_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Institution.SaveApplicationSettings_Click(sender, e);
}
