namespace AMFixIt.Core.Configuration;

/// <summary>
/// Command-line options. Unknown arguments are kept so they can be written to the log
/// rather than silently ignored.
/// </summary>
public sealed record AppOptions(bool DryRun, IReadOnlyList<string> UnknownArguments)
{
    /// <summary>Runs every check as normal but changes nothing, only logging what each fix would have done.</summary>
    public const string DryRunFlag = "--dry-run";

    /// <summary>
    /// Only used by AM Fix It itself. Starts it without a window, with administrator permission, to do one fix for
    /// the copy whose window is open. The next argument is the name that copy is listening on.
    /// </summary>
    public const string HelperFlag = "--fix-with-permission";

    public string? HelperFor { get; init; }

    public static AppOptions Default { get; } = new(false, []);

    public static AppOptions Parse(IEnumerable<string>? args)
    {
        var dryRun = false;
        var unknown = new List<string>();
        string? helperFor = null;
        var isName = false;

        foreach (var raw in args ?? [])
        {
            var arg = raw.Trim();
            if (isName)
            {
                // Always the same shape, so anything else is a mistake.
                helperFor = Guid.TryParseExact(arg, "N", out _) ? arg : null;
                isName = false;
                continue;
            }

            if (arg.Length == 0)
            {
                continue;
            }

            // Accept the common Windows spellings too, so a typo in a shortcut doesn't
            // quietly turn a test run into a real one.
            switch (arg.ToLowerInvariant())
            {
                case DryRunFlag:
                case "--dryrun":
                case "/dry-run":
                case "/dryrun":
                    dryRun = true;
                    break;
                case HelperFlag:
                    isName = true;
                    break;
                default:
                    unknown.Add(arg);
                    break;
            }
        }

        return new AppOptions(dryRun, unknown) { HelperFor = helperFor };
    }
}
