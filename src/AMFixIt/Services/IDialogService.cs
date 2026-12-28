namespace AMFixIt.Services;

/// <summary>Shows windows and messages. Behind an interface so view models can be tested without a screen.</summary>
public interface IDialogService
{
    void ShowMessage(string title, string message);

    /// <summary>A yes/no question. "No" is the default button, so pressing Enter is the safe choice.</summary>
    bool Confirm(string heading, string body, string yesText, string noText);

    /// <summary>Asks where to save a file. Starts in Documents.</summary>
    /// <returns>The chosen path, or null if the person cancelled.</returns>
    string? AskWhereToSave(string title, string suggestedName);

    /// <summary>Opens the licence window, where a key is entered or Pro is bought.</summary>
    void ShowLicence();

    /// <summary>Opens the list of past fixes.</summary>
    void ShowHistory(ViewModels.HistoryViewModel history);

    /// <summary>Opens the Wi-Fi watch beside the main window and starts it. Closing it stops the watch.</summary>
    void ShowWifiWatch(ViewModels.WifiWatchViewModel watch);
}
