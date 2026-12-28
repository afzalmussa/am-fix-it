namespace AMFixIt.Core.Platform;

/// <summary>Opens things for the person. Behind an interface so screens can be tested without opening windows.</summary>
public interface IShell
{
    void OpenFolder(string path);

    void OpenFile(string path);

    /// <summary>Only https addresses are opened.</summary>
    void OpenWebsite(string address);

    /// <summary>Opens a page of Windows' Settings. Only ms-settings addresses are opened.</summary>
    void OpenSettings(string address);

    /// <summary>Opens Windows' Device Manager, where devices can be switched on or off.</summary>
    void OpenDeviceManager();
}
