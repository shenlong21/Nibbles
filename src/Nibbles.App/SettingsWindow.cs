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

    public SettingsWindow(Settings settings, Action<string> theme, Action<double> fontSize) : base("Settings", PopupFrame.Narrow)
    {
        ComboBox themes = new() { ItemsSource = new[] { "System", "Dark", "Darcula", "Light" }, SelectedItem = settings.Theme, Width = Sizes.Field };
        themes.SelectionChanged += (_, _) => theme((string)themes.SelectedItem!);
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
            Children = { Row("Theme", themes), Row("Font size", size), Row("Version", new TextBlock { Text = Version }), close },
        };
    }

    private static DockPanel Row(string name, Control control)
    {
        DockPanel row = new() { Height = Sizes.Bar };
        DockPanel.SetDock(control, Dock.Right);
        control.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        row.Children.Add(control);
        row.Children.Add(new TextBlock { Text = name, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        return row;
    }
}
