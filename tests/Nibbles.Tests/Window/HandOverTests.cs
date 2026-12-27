using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Shell;
using Nibbles.Core.State;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>What a second start hands to the Nibbles that runs, through <see cref="OneRun"/> on a data folder of the test's
/// own, in one process: no second program is started.</summary>
public sealed class HandOverTests
{
    /// <summary>Never lets a real process bring a window forward.</summary>
    private static readonly OneRunOptions Quiet = new() { Limit = TimeSpan.FromSeconds(15), AllowForeground = _ => { } };

    /// <summary>A second start, away from the windows' thread, as another process is.</summary>
    private static async Task<StartOutcome> Start(string data, string? path, OneRunOptions? options = null)
    {
        Task<StartOutcome> starting = Task.Run(() => OneRun.StartAsync(data, path, options ?? Quiet));
        await Headless.Until(() => starting.IsCompleted, "the second start to end");
        return await starting;
    }

    private static async Task<OneRun> First(string data) => (await Start(data, null)).Run!;

    [Fact]
    public Task A_start_hands_over_nothing_a_folder_a_file_and_a_path_that_is_not_there() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string data = Folder();
        using OneRun run = await First(data);
        rig.Owner.Receive(run);
        string other = Folder("b.txt");
        MainWindow second = rig.Another(other);

        // Nothing: the window last in front.
        Assert.Equal(StartKind.HandedOver, (await Start(data, null)).Kind);
        Assert.Same(second, Front(rig));

        // A file in a window's folder: that window, with the file.
        File.WriteAllText(rig.PathOf("c.txt"), "c");
        Assert.Equal(StartKind.HandedOver, (await Start(data, rig.PathOf("c.txt"))).Kind);
        Assert.Same(rig.Window, Front(rig));
        Assert.Contains("c.txt", Names(rig.Window));

        // A folder: a window of its own.
        string third = Folder("d.txt");
        Assert.Equal(StartKind.HandedOver, (await Start(data, third)).Kind);
        await Headless.Until(() => rig.Owner.Windows.Count == 3, "the folder's window");
        Assert.Equal(third, OwnFolder(Front(rig)));

        // A path that is not there: the front window says so.
        string gone = Path.Combine(other, "nowhere");
        Assert.Equal(StartKind.HandedOver, (await Start(data, gone)).Kind);
        Assert.Contains(gone, Front(rig).GetVisualDescendants().OfType<Nibbles.Ui.StatusBar>().Single().Said);
        Assert.Equal(3, rig.Owner.Windows.Count);

        Front(rig).Close();
        second.Close();
        Delete(data, other, third);
    });

    [Fact]
    public Task A_request_the_sender_has_given_up_on_is_dropped() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string data = Folder();
        using OneRun run = await First(data);
        rig.Owner.Receive(run);
        File.WriteAllText(rig.PathOf("b.txt"), "b");

        // The windows' thread is held past the sender's limit, so the request waits for it until the sender has gone on.
        OneRunOptions hurried = Quiet with { Limit = TimeSpan.FromSeconds(1) };
        StartOutcome outcome = Task.Run(() => OneRun.StartAsync(data, rig.PathOf("b.txt"), hurried)).GetAwaiter().GetResult();
        Assert.Equal(ApartReason.NoAnswer, outcome.Apart);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.DoesNotContain("b.txt", Names(rig.Window));
        Delete(data);
    });

    [Fact]
    public Task With_no_window_left_a_start_is_not_taken_and_becomes_the_next_Nibbles() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string data = Folder();
        OneRun run = await First(data);
        rig.Owner.Receive(run);
        rig.Window.Close();

        // Told "no" for as long as the old one holds its place.
        StartOutcome refused = await Start(data, null, Quiet with { Limit = TimeSpan.FromSeconds(1) });
        Assert.Equal(ApartReason.NoAnswer, refused.Apart);
        run.Dispose();
        StartOutcome next = await Start(data, null);
        Assert.Equal(StartKind.TheOne, next.Kind);
        next.Run!.Dispose();
        Delete(data);
    });

    [Fact]
    public Task A_start_while_a_dialog_is_open_brings_the_dialog_and_opens_beneath_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string data = Folder();
        using OneRun run = await First(data);
        rig.Owner.Receive(run);
        rig.Window.ShowSettings();
        Avalonia.Controls.Window dialog = await Dialog(rig.Window);
        bool came = false;
        dialog.Activated += (_, _) => came = true;
        File.WriteAllText(rig.PathOf("b.txt"), "b");

        Assert.Equal(StartKind.HandedOver, (await Start(data, rig.PathOf("b.txt"))).Kind);

        Assert.True(came, "The dialog did not come forward");
        Assert.Contains("b.txt", Names(rig.Window));
        dialog.Close();
        Delete(data);
    });

    /// <summary>Main itself, in this process: where another holds the data folder, it hands the path over and ends with 0
    /// before any of Nibbles starts. The data folder is the run's own, which every test shares.</summary>
    [Fact]
    public Task A_second_Main_hands_over_and_ends_with_0_touching_nothing() => Headless.Run(async () =>
    {
        string? settings = Read("settings.json");
        string? session = Read("session.json");
        StartOutcome first = await Start(DataFolder.Root, null);
        using OneRun run = first.Run!;
        string? asked = null;
        run.Receive(request =>
        {
            asked = request.Path;
            return Task.FromResult(true);
        });
        string folder = Folder();

        Task<int> main = Task.Run(() => Program.Main([folder]));
        await Headless.Until(() => main.IsCompleted, "the second Main to end");

        Assert.Equal(0, await main);
        Assert.Equal(folder, asked);
        Assert.Equal(settings, Read("settings.json"));
        Assert.Equal(session, Read("session.json"));
        Delete(folder);
    });

    private static string? Read(string name) => File.Exists(DataFolder.Of(name)) ? File.ReadAllText(DataFolder.Of(name)) : null;
}
