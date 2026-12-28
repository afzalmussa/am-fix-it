using System.Windows;

namespace AMFixIt.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void Window_SourceInitialized(object? sender, EventArgs e) => WindowSizing.FitToWorkArea(this);
}
