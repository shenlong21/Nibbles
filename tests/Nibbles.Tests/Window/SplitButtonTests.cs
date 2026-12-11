using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The shared split button (<see cref="Buttons.Split"/>): the main part runs, the arrow drops the choices.</summary>
public sealed class SplitButtonTests
{
    private static Button Part(SplitButton split, string name) => split.GetVisualDescendants().OfType<Button>().Single(button => button.Name == name);

    private static Point Middle(Visual part, Visual window) => part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), window)!.Value;

    private static Avalonia.Controls.Window Show(Control content, string appearance = "Light")
    {
        Themes.Load();
        new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
        Avalonia.Controls.Window window = new() { Content = new StackPanel { Margin = new Thickness(Gaps.Page), HorizontalAlignment = HorizontalAlignment.Left, Children = { content } }, Width = 320, Height = 180 };
        window.Show();
        return window;
    }

    [Fact]
    public Task The_main_part_runs_and_the_arrow_drops_the_choices_of_which_one_runs() => Headless.Run(async () =>
    {
        List<string> ran = [];
        SplitButton split = Buttons.Split("Commit", () => ran.Add("main"), ("Commit and Push", () => ran.Add("push")));
        Avalonia.Controls.Window window = Show(split);

        window.MouseDown(Middle(Part(split, "PART_PrimaryButton"), window), MouseButton.Left);
        window.MouseUp(Middle(Part(split, "PART_PrimaryButton"), window), MouseButton.Left);
        Assert.Equal(["main"], ran);

        window.MouseDown(Middle(Part(split, "PART_SecondaryButton"), window), MouseButton.Left);
        window.MouseUp(Middle(Part(split, "PART_SecondaryButton"), window), MouseButton.Left);
        await Headless.Until(() => Row(window, "Commit and Push") is not null, "the drop-down");
        Assert.Equal(["main"], ran);
        Rig.Shot(window, "split-button-open");

        MenuItem choice = Row(window, "Commit and Push")!;
        choice.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(["main", "push"], ran);
        window.Close();
    });

    [Fact]
    public Task A_greyed_split_button_runs_neither_part() => Headless.Run(async () =>
    {
        List<string> ran = [];
        SplitButton split = Buttons.PrimarySplit("Commit", () => ran.Add("main"), ("Commit and Push", () => ran.Add("push")));
        split.IsEnabled = false;
        Avalonia.Controls.Window window = Show(split);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        foreach (string name in new[] { "PART_PrimaryButton", "PART_SecondaryButton" })
        {
            window.MouseDown(Middle(Part(split, name), window), MouseButton.Left);
            window.MouseUp(Middle(Part(split, name), window), MouseButton.Left);
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Empty(ran);
        Assert.Null(Row(window, "Commit and Push"));
        Rig.Shot(window, "split-button-greyed");
        window.Close();
    });

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task The_split_button_stands_as_tall_as_a_button_and_wears_the_accent_when_primary(string appearance) => Headless.Run(async () =>
    {
        Button plain = Buttons.Of("Commit");
        SplitButton split = Buttons.Split("Commit", () => { });
        SplitButton primary = Buttons.PrimarySplit("Commit", () => { });
        Avalonia.Controls.Window window = Show(new StackPanel { Spacing = Gaps.Normal, Children = { plain, split, primary } }, appearance);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        Assert.Equal(plain.Bounds.Height, split.Bounds.Height);
        Assert.Equal(plain.Bounds.Height, primary.Bounds.Height);
        Assert.Contains(StyleClasses.Accent, primary.Classes);
        Assert.DoesNotContain(StyleClasses.Accent, split.Classes);
        Rig.Shot(window, "split-button-" + appearance.ToLowerInvariant());
        window.Close();
    });

    private static MenuItem? Row(TopLevel window, string words) => window.GetVisualDescendants().OfType<MenuItem>()
        .FirstOrDefault(item => Avalonia.Automation.AutomationProperties.GetName(item) == words);
}

/// <summary>The shared <see cref="AskPopup"/>: it tells what is typed, what is chosen on Enter, and Escape.</summary>
public sealed class AskPopupTests
{
    [Fact]
    public Task The_popup_tells_what_is_typed_what_is_chosen_and_that_it_was_given_up() => Headless.Run(async () =>
    {
        Themes.Load();
        new Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Application.Current!);
        List<string> told = [];
        AskPopup popup = new("Go to Line", "Line or line:column", "Current line 12 of 340") { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(Gaps.Page) };
        popup.Typed += text => told.Add("typed " + text);
        popup.Chosen += text => told.Add("chosen " + text);
        popup.GaveUp += () => told.Add("gave up");
        Avalonia.Controls.Window window = new() { Content = popup, Width = 460, Height = 160 };
        window.Show();
        popup.FocusField();

        window.KeyTextInput("12");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal("12", popup.Text);
        Assert.Contains("typed 12", told);
        Rig.Shot(window, "ask-popup");

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal("chosen 12", told[^1]);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Equal("gave up", told[^1]);

        popup.Hint = string.Empty;
        Assert.Equal("Go to Line", Avalonia.Automation.AutomationProperties.GetName(popup));
        window.Close();
    });
}
