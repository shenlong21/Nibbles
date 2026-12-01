using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Nibbles.App;

/// <summary>The settings: theme, font size, and which version this is.</summary>
internal sealed class SettingsWindow : Window
{
    /// <summary>The version in Directory.Build.props, without the commit a build adds after it.</summary>
    public static string Version { get; } = typeof(SettingsWindow).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public SettingsWindow(Settings settings, Action<string> theme, Action<double> fontSize)
    {
        Title = "Settings";
        Width = 380;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this[!BackgroundProperty] = this.GetResourceObservable("PanelBrush").ToBinding();

        ComboBox themes = new() { ItemsSource = new[] { "System", "Dark", "Light" }, SelectedItem = settings.Theme, Width = 160 };
        themes.SelectionChanged += (_, _) => theme((string)themes.SelectedItem!);
        NumericUpDown size = new() { Minimum = 8, Maximum = 32, Increment = 1, FormatString = "0", Value = (decimal)settings.FontSize, Width = 160 };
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
            Margin = new Thickness(20),
            Spacing = 14,
            Children = { Row("Theme", themes), Row("Font size", size), Row("Version", new TextBlock { Text = Version }), close },
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }

    private static DockPanel Row(string name, Control control)
    {
        DockPanel row = new() { Height = 34 };
        DockPanel.SetDock(control, Dock.Right);
        control.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        row.Children.Add(control);
        row.Children.Add(new TextBlock { Text = name, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        return row;
    }
}
