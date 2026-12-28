using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Connections;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A secret typed into a dialog is not in the crash log, should an error after it carry it.</summary>
public sealed class SecretsInCrashLogTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-crash-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private string Logged(string words)
    {
        CrashLog.Write("b", "x", new InvalidOperationException(words), false, folder);
        return File.ReadAllText(Path.Combine(folder, CrashLog.FileName));
    }

    [Fact]
    public Task What_is_typed_into_the_secret_question_is_not_logged() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Task<string?> asked = Dialogs.AskSecretAsync(rig.Window, "web", "Password:");
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "the question");
        Avalonia.Controls.Window dialog = rig.Window.OwnedWindows[0];
        await Headless.Until(() => dialog.FocusManager?.GetFocusedElement() is TextBox, "the box to take the keys");

        dialog.KeyTextInput("fake-Gannet-asked");
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

        Assert.Equal("fake-Gannet-asked", await asked);
        Assert.Contains("refused (hidden)", Logged("refused fake-Gannet-asked"));
    });

    [Fact]
    public Task What_is_typed_into_the_connection_dialog_is_not_logged() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ConnectionDialog dialog = new(null, SecretPlace.Keyring);
        Task<ConnectionEdit?> made = dialog.ShowDialog<ConnectionEdit?>(rig.Window);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        dialog.GetVisualDescendants().OfType<TextBox>().Single(box => box.PasswordChar != default).Text = "fake-Gannet-saved";

        // Saved or not: it has been typed, though the dialog still wants a host.
        dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Save")).RaiseEvent(new(Button.ClickEvent));

        Assert.Contains("refused (hidden)", Logged("refused fake-Gannet-saved"));
        dialog.Close();
        await made;
    });
}
