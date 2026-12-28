namespace AMFixIt.Core.Platform;

/// <summary>Opens things for the person. Behind an interface so screens can be tested without opening windows.</summary>
public interface IShell
{
    void OpenFolder(string path);

    void OpenFile(string path);

    /// <summary>Only https addresses are opened.</summary>
    void OpenWebsite(string address);

    /// <summary>Opens a page of Windows' Settings, or the list of Wi-Fi networks. Only ms-settings and ms-availablenetworks addresses are opened.</summary>
    void OpenSettings(string address);

    /// <summary>
    /// Opens the page Windows itself uses to bring up a hotel's or café's sign-in page. It's a plain http address on
    /// purpose, because sign-in pages can only step in on those.
    /// </summary>
    void OpenSignInPage();

    /// <summary>Opens Windows' Device Manager, where devices can be switched on or off.</summary>
    void OpenDeviceManager();
}
