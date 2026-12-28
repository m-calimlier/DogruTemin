namespace DogruTemin.Wpf.Features.Contracts;

internal interface IWorkspaceNavigation
{
    string CurrentView { get; }
    void ShowView(string view);
}
