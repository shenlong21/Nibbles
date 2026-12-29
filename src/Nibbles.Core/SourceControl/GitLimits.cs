namespace Nibbles.Core.SourceControl;

/// <summary>How long Git may take before Nibbles ends it, and the clock those times are counted by. A real run takes
/// <see cref="Default"/>.</summary>
public sealed record GitLimits
{
    public static GitLimits Default { get; } = new();

    /// <summary>A command that only looks (status, diff, log).</summary>
    public TimeSpan Look { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>A command that changes something (commit, push). A commit of ticked files is one of these as a whole.</summary>
    public TimeSpan Change { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>How long a clone, which may rightly take longer than any limit, may say nothing.</summary>
    public TimeSpan Silence { get; init; } = TimeSpan.FromMinutes(10);

    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>Where Git is looked for, in place of the PATH; a test's own. Null for the PATH.</summary>
    public string? SearchPath { get; init; }
}
