using Xunit;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Scripts;

namespace Nibbles.UnitTests;

public sealed class LanguagesTests
{
    [Fact]
    public void NoExtensionOrNameBelongsToTwoLanguages()
    {
        string[] all = [.. Languages.All.SelectMany(language => language.Extensions.Concat(language.FileNames))];
        Assert.Equal(all.Length, all.Distinct().Count());
        Assert.All(all, each => Assert.Equal(each.ToLowerInvariant(), each));
    }

    [Theory]
    [InlineData(@"C:\a\Build.PS1", "powershell")]
    [InlineData("x.psd1", "powershell-module")]
    [InlineData("notes.markdown", "markdown")]
    [InlineData("settings.jsonc", "jsonc")]
    [InlineData(".gitignore", "git")]
    [InlineData("README", null)]
    public void AFileIsKnownByItsNameThenItsExtension(string path, string? id) => Assert.Equal(id, Languages.Of(path)?.Id);

    [Theory]
    [InlineData("deploy.sh", true)]
    [InlineData("/srv/a/Run.BASH", true)]
    [InlineData("tool.zsh", false)]
    [InlineData("build.ps1", false)]
    [InlineData("README", false)]
    public void OnlyAShellScriptRunsOnAServer(string path, bool runs) => Assert.Equal(runs, Languages.Of(path)?.RunsOnServer == true);

    [Fact]
    public void EachShellRunsOneLanguageWhoseScriptsItWrites()
    {
        foreach (ShellType shell in Enum.GetValues<ShellType>())
        {
            Assert.Single(Languages.All, language => language.Runs == shell);
        }
        Assert.Equal(".ps1", Languages.ScriptExtension(ShellType.PowerShell));
        Assert.Equal(".sh", Languages.ScriptExtension(ShellType.GitBash));
    }

    [Theory]
    [InlineData("a.ps1", "powershell", "powershell")]
    [InlineData("a.zsh", "bash", "shellscript")]
    [InlineData("a.jsonc", "json", "jsonc")]
    [InlineData("a.yml", "yaml", "yaml")]
    public void AFilesServerAndProtocolIdComeFromItsLanguage(string path, string server, string protocol)
    {
        Assert.Equal(server, LspServers.For(path)?.Id);
        Assert.Equal(protocol, LspServerKind.LanguageId(path));
    }

    [Fact]
    public void AFileWithNoServerHasNone() => Assert.Null(LspServers.For("a.md"));
}
