namespace AMFixIt.Core.Configuration;

/// <summary>
/// Where the app keeps its own files: %LocalAppData%\AMSoftware\FixIt on Windows. It's the signed-in
/// person's own folder, because the app doesn't run as administrator.
/// </summary>
public static class AppPaths
{
    public static string DataRoot { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AMSoftware", "FixIt");

    /// <summary>The last fix, and what was there before it, so it can be undone.</summary>
    public static string LastFix => Path.Combine(DataRoot, "last-fix.json");

    /// <summary>The Pro licence, encrypted so only this Windows account can read it.</summary>
    public static string Licence => Path.Combine(DataRoot, "licence.dat");

    /// <summary>Every fix made, for Pro's history.</summary>
    public static string History => Path.Combine(DataRoot, "history.json");

    public static string Logs => Path.Combine(DataRoot, "logs");
}
