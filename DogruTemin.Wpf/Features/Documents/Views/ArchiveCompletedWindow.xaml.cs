using System.Windows;

namespace DogruTemin.Wpf;

public partial class ArchiveCompletedWindow : Window
{
    public ArchiveCompletedWindow() => InitializeComponent();

    private void Confirm_Click(object sender, RoutedEventArgs e) => Close();
}
