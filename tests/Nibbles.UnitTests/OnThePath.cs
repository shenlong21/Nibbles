namespace Nibbles.UnitTests;

/// <summary>A folder put first on the PATH the tests' own process has, until it is disposed. The others are left as they are, so
/// tests that run beside it still find their programs.</summary>
internal sealed class OnThePath : IDisposable
{
    private static readonly Lock Gate = new();
    private readonly string folder;

    private OnThePath(string folder) => this.folder = folder;

    public static OnThePath With(string folder)
    {
        Change(entries => entries.Prepend(folder));
        return new OnThePath(folder);
    }

    public void Dispose() => Change(entries => entries.Where(entry => entry != folder));

    private static void Change(Func<IEnumerable<string>, IEnumerable<string>> change)
    {
        lock (Gate)
        {
            string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            Environment.SetEnvironmentVariable("PATH", string.Join(Path.PathSeparator, change(path.Split(Path.PathSeparator))));
        }
    }
}
