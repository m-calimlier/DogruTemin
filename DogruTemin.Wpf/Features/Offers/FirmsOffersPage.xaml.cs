using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Offers;
public partial class FirmsOffersPage : UserControl
{
    public FirmsOffersPage() => InitializeComponent();
    private void AddOrUpdateFirm_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.AddOrUpdateFirm_Click(sender, e);
    private void OfferEditorDate_Changed(object sender, RoutedPropertyChangedEventArgs<DateTime?> e) => WorkspaceActionRouter.Find(this)?.Offers.OfferEditorDate_Changed(sender, e);
    private void OfferEditorText_Changed(object sender, TextChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Offers.OfferEditorText_Changed(sender, e);
    private void OfferFirmSelector_SelectionChanged(object sender, SelectionChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Offers.OfferFirmSelector_SelectionChanged(sender, e);
    private void OfferGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e) => WorkspaceActionRouter.Find(this)?.Offers.OfferGrid_CellEditEnding(sender, e);
    private void RowDelete_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.RowDelete_Click(sender, e);
    private void RowEdit_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.RowEdit_Click(sender, e);
    private void SaveOffer_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Offers.SaveOffer_Click(sender, e);
    private void TransientFirmEditor_TextChanged(object sender, TextChangedEventArgs e) => WorkspaceActionRouter.Find(this)?.Catalog.TransientFirmEditor_TextChanged(sender, e);
}
