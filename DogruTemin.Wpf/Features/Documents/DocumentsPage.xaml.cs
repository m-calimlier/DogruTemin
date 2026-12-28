using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Documents;
public partial class DocumentsPage : UserControl
{
    public DocumentsPage() => InitializeComponent();
    private void AnyDate_Changed(object? sender, RoutedPropertyChangedEventArgs<DateTime?> e) => WorkspaceActionRouter.Find(this)?.Documents.AnyDate_Changed(sender, e);
    private void DocumentThumbnail_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.DocumentThumbnail_Click(sender, e);
    private void OutputGroupPdf_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.OutputGroupPdf_Click(sender, e);
    private void ArchiveOperation_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Documents.ArchiveOperation_Click(sender, e);
}
