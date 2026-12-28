using System.Windows;
using AMFixIt.Views;
using Microsoft.Win32;

namespace AMFixIt.Services;

public sealed class DialogService : IDialogService
{
    public ViewModels.LicenceViewModel? Licence { get; set; }

    public void ShowLicence()
    {
        if (Licence is not null)
        {
            new LicenceWindow { DataContext = Licence, Owner = ActiveWindow() }.ShowDialog();
        }
    }

    public void ShowMessage(string title, string message) => MessageWindow.Show(ActiveWindow(), title, message);

    public void ShowHistory(ViewModels.HistoryViewModel history)
    {
        history.Load();
        new HistoryWindow { DataContext = history, Owner = ActiveWindow() }.ShowDialog();
    }

    public void ShowWifiWatch(ViewModels.WifiWatchViewModel watch)
    {
        new WifiWatchWindow { DataContext = watch, Owner = ActiveWindow() }.Show();
        _ = watch.StartAsync();
    }

    public bool Confirm(string heading, string body, string yesText, string noText) =>
        // The main (default) button is the safe "no", so pressing Enter never starts anything.
        ChoiceWindow.Show(ActiveWindow(), new Choice(heading, body, PrimaryText: noText, SecondaryText: yesText)) == ChoiceResult.Secondary;

    public string? AskWhereToSave(string title, string suggestedName)
    {
        var report = suggestedName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);
        var dialog = new SaveFileDialog
        {
            Title = title,
            FileName = suggestedName,
            DefaultExt = report ? ".txt" : ".json",
            Filter = report ? "Report (*.txt)|*.txt" : "Support details (*.json)|*.json",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog(ActiveWindow()) == true ? dialog.FileName : null;
    }

    private static Window? ActiveWindow() =>
        Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;
}
