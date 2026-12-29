namespace Nibbles.Core.SourceControl;

/// <summary>The lock files Git's commands make, so that one left by a command Nibbles ended can be named. They are only
/// looked for: whose a lock is cannot be known, so none is ever deleted. A submodule's own are not looked for.</summary>
public static class GitLocks
{
    /// <summary>The lock files there are now, by their full paths.</summary>
    /// <param name="gitDirectory">The working tree's own Git directory (<c>rev-parse --git-dir</c>).</param>
    /// <param name="commonDirectory">The one its worktrees share (<c>rev-parse --git-common-dir</c>).</param>
    public static IReadOnlyList<string> In(string gitDirectory, string commonDirectory)
    {
        List<string> locks = [.. new[] { "index.lock", "HEAD.lock" }.Select(name => Path.Combine(gitDirectory, name))
            .Concat(new[] { "config.lock", "packed-refs.lock", "shallow.lock" }.Select(name => Path.Combine(commonDirectory, name)))
            .Where(File.Exists)];
        try
        {
            string refs = Path.Combine(commonDirectory, "refs");
            if (Directory.Exists(refs))
            {
                locks.AddRange(Directory.EnumerateFiles(refs, "*.lock", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }));
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // What cannot be read cannot be named.
        }
        return locks;
    }
}
