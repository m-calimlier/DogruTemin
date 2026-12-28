using DogruTemin.Wpf.Models;
using System.Windows.Interop;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Offers;
internal sealed partial class OffersModule : global::DogruTemin.Wpf.Features.FeatureModule, Contracts.IOfferEditor
{
    internal OffersModule(WorkspaceContext context) : base(context)
    {
    }

    private Firm? _offerEditingFirm;
    private bool _suppressOfferEditorEvents;
    private bool _suppressOfferSelection;

    public string? EditingFirmId => _offerEditingFirm?.Id;

    public void Reset()
    {
        _offerEditingFirm = null;
        Context.Session.OfferEditorDirty = false;
        _suppressOfferSelection = true;
        try
        {
            View<System.Windows.Controls.ComboBox>("OfferFirmSelector").SelectedItem = null;
        }
        finally
        {
            _suppressOfferSelection = false;
        }
    }

    public void RestoreSelection()
    {
        if (_offerEditingFirm is null || !Context.State.Firms.Contains(_offerEditingFirm))
            return;
        _suppressOfferSelection = true;
        try
        {
            View<System.Windows.Controls.ComboBox>("OfferFirmSelector").SelectedItem = _offerEditingFirm;
        }
        finally
        {
            _suppressOfferSelection = false;
        }
    }
}
