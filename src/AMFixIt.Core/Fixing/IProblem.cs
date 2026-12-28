namespace AMFixIt.Core.Fixing;

/// <summary>
/// One of the problems on the first screen, such as no sound. Reads what it needs from Windows, decides what's wrong,
/// and makes and undoes its own fixes. The screen is the same for every problem.
/// </summary>
public interface IProblem
{
    /// <summary>A short name for the log and the support file, such as "sound".</summary>
    string Name { get; }

    string Heading { get; }

    string CheckingText { get; }

    /// <summary>Shown when the check couldn't run at all.</summary>
    string CouldntReadText { get; }

    /// <summary>Reads from Windows and checks. Fixes act on what this last read.</summary>
    Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default);

    string Summary(IReadOnlyList<Finding> found);

    Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default);

    /// <summary>Whether an undo saved earlier belongs to this problem.</summary>
    bool Owns(UndoStep step);

    Task<bool> UndoAsync(UndoStep step);

    /// <summary>What the last check read, as a support file. Null before the first check.</summary>
    string? SupportDetails(string version, string windows, DateTimeOffset saved);
}

/// <summary>Something else the person can do on a problem's screen, such as play a test sound.</summary>
/// <param name="Run">Returns a message to show afterwards, or null for none.</param>
public sealed record ProblemAction(string Text, Func<Task<string?>> Run, bool IsLink = false);
