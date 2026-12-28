namespace DogruTemin.Wpf.Features.Contracts;

internal interface IOfferEditor
{
    string? EditingFirmId { get; }
    void Reset();
    void RestoreSelection();
    void PrepareOffersView();
    bool TryCommitOfferGrid();
    bool SaveOfferEditor(bool showErrors);
    void ShowOfferSaved();
}
