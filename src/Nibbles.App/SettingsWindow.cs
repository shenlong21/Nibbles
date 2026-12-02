using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Nibbles.App;

/// <summary>The settings: theme, font size, and which version this is.</summary>
internal sealed class SettingsWindow : DialogWindow
{
    /// <summary>The version in Directory.Build.props, without the commit a build adds after it.</summary>
    public static string Version { get; } = typeof(SettingsWindow).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public SettingsWindow(Settings settings, Action<string> theme, Action<string> appearance, Action<double> fontSize) : base("Settings", PopupFrame.Narrow)
    {
        ComboBox themes = new() { ItemsSource = Themes.Palettes.Select(p => p.Name).ToList(), SelectedItem = Themes.Find(settings.Theme).Name, Width = Sizes.Field };
        themes.SelectionChanged += (_, _) => theme((string)themes.SelectedItem!);
        ComboBox looks = new() { ItemsSource = new[] { "System", "Dark", "Light" }, SelectedItem = settings.Appearance, Width = Sizes.Field };
        looks.SelectionChanged += (_, _) => appearance((string)looks.SelectedItem!);
        Button folder = new() { Content = "Open themes folder", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        folder.Click += (_, _) =>
        {
            Directory.CreateDirectory(Themes.UserFolder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Themes.UserFolder) { UseShellExecute = true });
        };
        NumericUpDown size = new() { Minimum = (decimal)TextSizes.EditorLeast, Maximum = (decimal)TextSizes.EditorMost, Increment = 1, FormatString = "0", Value = (decimal)settings.FontSize, Width = Sizes.Field };
        size.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } value)
            {
                fontSize((double)value);
            }
        };
        Button close = new() { Content = "Close", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        close.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = Insets.Page,
            Spacing = Gaps.Group,
            Children =
            {
                Row("Theme", themes), Row("Appearance", looks), folder,
                new TextBlock
                {
                    Text = Themes.Problems.Count == 0 ? "Put a palette file (.json) there to add a theme."
                        : string.Join(Environment.NewLine, Themes.Problems),
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    Opacity = Fades.Dim,
                },
                Row("Font size", size), Row("Version", new TextBlock { Text = Version }), close,
            },
        };
    }

    private static DockPanel Row(string name, Control control)
    {
        DockPanel row = new() { Height = Sizes.Control };
        DockPanel.SetDock(control, Dock.Right);
        control.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        row.Children.Add(control);
        row.Children.Add(new TextBlock { Text = name, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        return row;
    }
}
