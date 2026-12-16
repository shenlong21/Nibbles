using System.Reflection;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What each assembly may stand on. Core is the logic with no window: it never takes Avalonia, so it stays testable
/// without one and usable from any thread. No library takes the App, which puts them together. A new project adds its row.</summary>
public sealed class LayeringTests
{
    private static readonly (Assembly Assembly, string[] Forbidden)[] Rules =
    [
        (typeof(Core.Files.AtomicFile).Assembly, ["Avalonia", "Passenger", "Nibbles.App", "Nibbles.Terminal", "Nibbles.Remote", "Renci.SshNet"]),
        (typeof(Remote.SshNetLink).Assembly, ["Avalonia", "Passenger", "Nibbles.Ui", "Nibbles.Editor", "Nibbles.Terminal", "Nibbles.App"]),
        (typeof(Terminal.TerminalLine).Assembly, ["Nibbles.App"]),
        (typeof(Ui.Gaps).Assembly, ["Nibbles.App", "Nibbles.Terminal", "Nibbles.Editor", "Passenger.Editor", "Nibbles.Remote", "Renci.SshNet"]),
        (typeof(Editor.EditorTab).Assembly, ["Nibbles.App", "Nibbles.Terminal", "Nibbles.Remote", "Renci.SshNet"]),
        (typeof(Passenger.Editor.CodeEditor).Assembly, ["Nibbles"]),
        (typeof(Passenger.Text.TextDocument).Assembly, ["Nibbles", "Avalonia"]),
    ];

    [Fact]
    public void Each_assembly_stands_only_on_what_it_may()
    {
        List<string> wrong = [];
        foreach ((Assembly assembly, string[] forbidden) in Rules)
        {
            foreach (AssemblyName used in assembly.GetReferencedAssemblies())
            {
                string name = used.Name ?? string.Empty;
                if (forbidden.Any(no => name == no || name.StartsWith(no + ".", StringComparison.Ordinal)))
                {
                    wrong.Add($"{assembly.GetName().Name} uses {name}");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }
}
