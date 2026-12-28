using System.Windows;
using AMFixIt.ViewModels;

namespace AMFixIt.Views;

public partial class WifiWatchWindow : Window
{
    public WifiWatchWindow()
    {
        InitializeComponent();

        // Closing the window ends the watch. Nothing carries on in the background.
        Closed += (_, _) => (DataContext as WifiWatchViewModel)?.Stop();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
