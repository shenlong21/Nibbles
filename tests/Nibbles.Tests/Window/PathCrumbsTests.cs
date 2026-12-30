using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A path's crumbs take a typed path in their place: a click on the empty end or <c>BeginTyping()</c> shows a field
/// holding the current path; Enter goes, Escape or leaving gives the crumbs back.</summary>
public sealed class PathCrumbsTests
{
    private const string Here = "/home/me/site";

    private sealed record Hosted(Avalonia.Controls.Window Window, PathCrumbs Crumbs, Button Other, List<string> Went, List<string> Opened) : IDisposable
    {
        public TextBox? Field => Crumbs.GetVisualDescendants().OfType<TextBox>().SingleOrDefault();

        public List<Button> Buttons => [.. Crumbs.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible)];

        public void Dispose() => Window.Close();

        public async Task Press(PhysicalKey key)
        {
            Window.KeyPressQwerty(key, RawInputModifiers.None);
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            await Headless.Pass(TimeSpan.FromMilliseconds(20));
        }
    }

    private static async Task<Hosted> Host(bool typing = true)
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
        List<string> went = [];
        List<string> opened = [];
        PathCrumbs crumbs = new() { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        crumbs.Show(new[] { "home", "me", "site" }.Select(name => new Crumb(name, _ => opened.Add(name))));
        if (typing)
        {
            crumbs.Typing(() => Here, went.Add);
        }
        Button other = new() { Content = "Elsewhere", Focusable = true };
        Avalonia.Controls.Window window = new() { Content = new StackPanel { Children = { crumbs, other } }, Width = 500, Height = 80 };
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        return new Hosted(window, crumbs, other, went, opened);
    }

    [Fact]
    public Task A_click_on_the_empty_end_puts_a_field_with_the_current_path_in_the_crumbs_place() => Headless.Run(async () =>
    {
        using Hosted host = await Host();
        Assert.Null(host.Field);
        Assert.Equal(3, host.Buttons.Count);
        Rig.Shot(host.Window, "path-crumbs");

        // A click on a crumb lists that folder, and does not type.
        // In its middle: a pressed button draws in a little, and on a slow run a release at its rounded corner is outside it.
        Button crumb = host.Buttons[1];
        Point onCrumb = crumb.TranslatePoint(new Rect(crumb.Bounds.Size).Center, host.Window)!.Value;
        await Headless.Until(() => host.Window.InputHitTest(onCrumb) is Visual hit && (hit == crumb || crumb.IsVisualAncestorOf(hit)), "the crumb to be drawn");
        Rig.Press(host.Window, onCrumb);
        Assert.Equal(["me"], host.Opened);
        Assert.Null(host.Field);

        Point empty = new(host.Window.Width - 20, 10);
        Rig.Press(host.Window, empty);
        await Headless.Until(() => host.Field is { IsFocused: true }, "the field to take the keys");

        Assert.Equal(Here, host.Field!.Text);
        Assert.Empty(host.Buttons);
        Assert.True(host.Crumbs.IsTyping);
        Rig.Shot(host.Window, "path-crumbs-typing");
    });

    [Fact]
    public Task BeginTyping_does_the_same_and_Enter_goes_to_what_was_typed_and_gives_the_crumbs_back() => Headless.Run(async () =>
    {
        using Hosted host = await Host();
        host.Crumbs.BeginTyping();
        await Headless.Until(() => host.Field is { IsFocused: true }, "the field to take the keys");

        host.Field!.Text = "~/logs";
        await host.Press(PhysicalKey.Enter);

        Assert.Equal(["~/logs"], host.Went);
        Assert.Null(host.Field);
        Assert.False(host.Crumbs.IsTyping);
        Assert.Equal(3, host.Buttons.Count);
    });

    [Fact]
    public Task Escape_and_leaving_the_field_give_the_crumbs_back_and_go_nowhere() => Headless.Run(async () =>
    {
        using Hosted host = await Host();
        host.Crumbs.BeginTyping();
        await Headless.Until(() => host.Field is { IsFocused: true }, "the field to take the keys");
        host.Field!.Text = "/elsewhere";
        await host.Press(PhysicalKey.Escape);
        Assert.Null(host.Field);
        Assert.Equal(3, host.Buttons.Count);

        host.Crumbs.BeginTyping();
        await Headless.Until(() => host.Field is { IsFocused: true }, "the field to take the keys again");
        Assert.Equal(Here, host.Field!.Text);
        host.Other.Focus();
        await Headless.Until(() => host.Field is null, "the crumbs to come back");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal(3, host.Buttons.Count);
        Assert.Empty(host.Went);
    });

    [Fact]
    public Task Crumbs_given_no_typing_take_no_typed_path() => Headless.Run(async () =>
    {
        using Hosted host = await Host(typing: false);
        host.Crumbs.BeginTyping();
        Point empty = new(host.Window.Width - 20, 10);
        host.Window.MouseDown(empty, MouseButton.Left);
        host.Window.MouseUp(empty, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        Assert.Null(host.Field);
        Assert.False(host.Crumbs.IsTyping);
    });
}
