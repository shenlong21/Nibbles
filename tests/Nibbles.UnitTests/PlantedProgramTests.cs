using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>The shells, ssh and the file manager are never looked for in the folder that is open, even where the PATH holds
/// it: a project puts there what it likes.</summary>
public sealed class PlantedProgramTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-planted-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData(ShellType.PowerShell)]
    [InlineData(ShellType.GitBash)]
    public void A_shell_planted_in_the_open_folder_is_not_the_one_started(ShellType type)
    {
        string program = type == ShellType.PowerShell ? "pwsh" : "bash";
        // On Windows Git's bash is found beside the git on the PATH, so a planted git would name the folder above's bash.
        string planted = OperatingSystem.IsWindows() && type == ShellType.GitBash
            ? Plant(Path.Combine("bin", "bash.exe"))
            : Plant(Path.Combine("open", Exe(program)));
        Plant(Path.Combine("open", Exe("git")));
        string open = Path.Combine(folder, "open");

        Assert.NotEqual(planted, Shells.Find(type, open, open));
    }

    [Fact]
    public void An_ssh_planted_in_the_open_folder_is_not_found()
    {
        string planted = Plant(Path.Combine("open", Exe("ssh")));
        string open = Path.Combine(folder, "open");

        Assert.NotEqual(planted, Ssh.Find(open, open));

        string real = Plant(Path.Combine("tools", Exe("ssh")));
        Assert.Equal(real, Ssh.Find(open, string.Join(Path.PathSeparator, open, Path.Combine(folder, "tools"))));
    }

    [Fact]
    public void A_file_manager_planted_in_the_open_folder_is_not_started()
    {
        string name = Exe(OperatingSystem.IsWindows() ? "explorer" : "xdg-open");
        Plant(Path.Combine("open", name));
        string open = Path.Combine(folder, "open");
        string file = Path.Combine(open, "a.txt");

        Assert.Null(FileManager.Showing(file, open, open));

        string real = Plant(Path.Combine("tools", name));
        Assert.Equal(real, FileManager.Showing(file, open, string.Join(Path.PathSeparator, open, Path.Combine(folder, "tools")))!.FileName);
    }

    private static string Exe(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    private string Plant(string relative)
    {
        string file = Path.Combine(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, string.Empty);
        return file;
    }
}
