namespace AMFixIt.Core.Fixing;

public enum FixOutcome
{
    /// <summary>The change was made. Whether it fixed the problem is decided by checking again.</summary>
    Done,

    /// <summary>Windows wouldn't make the change.</summary>
    Failed,

    /// <summary>The person said no when Windows asked for permission.</summary>
    PermissionRefused,

    /// <summary>The part that has permission started but stopped answering.</summary>
    LostTouch,

    /// <summary>Test mode: nothing was changed.</summary>
    DryRun,
}

/// <summary>How a fix went, and how to put things back if it can be undone.</summary>
public sealed record FixResult(FixOutcome Outcome, UndoStep? Undo = null)
{
    public static FixResult Failed { get; } = new(FixOutcome.Failed);
}

/// <summary>What was there before a fix, so it can be put back.</summary>
/// <param name="Description">Shown next to the Undo button, such as "Sound was moved to Speakers".</param>
public sealed record UndoStep(FixKind Kind, string Target, string Description, DateTimeOffset At)
{
    /// <summary>For an output's or a program's volume: the volume from 0 to 1 before the fix.</summary>
    public double? Volume { get; init; }

    public bool? Muted { get; init; }

    /// <summary>For choosing an output: the one sound went to before.</summary>
    public string? PreviousOutput { get; init; }

    /// <summary>For a program's sound: which output it plays on.</summary>
    public string? Output { get; init; }

    /// <summary>For choosing a printer: the one documents went to before.</summary>
    public string? PreviousPrinter { get; init; }
}
