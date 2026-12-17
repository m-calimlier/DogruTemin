using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;

namespace DogruTemin.Wpf.Features.Safety;
public partial class SafetyPage : UserControl
{
    public SafetyPage() => InitializeComponent();
    private void CreateDiagnosticPackage_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.CreateDiagnosticPackage_Click(sender, e);
    private void CreateSafetyBackup_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.CreateSafetyBackup_Click(sender, e);
    private void OpenBackupFolder_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.OpenBackupFolder_Click(sender, e);
    private void OpenDataFolder_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.OpenDataFolder_Click(sender, e);
    private void OpenLogFolder_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.OpenLogFolder_Click(sender, e);
    private void RestoreSafetyBackup_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.RestoreSafetyBackup_Click(sender, e);
    private void RunIntegrityCheck_Click(object sender, RoutedEventArgs e) => WorkspaceActionRouter.Find(this)?.Safety.RunIntegrityCheck_Click(sender, e);
}
