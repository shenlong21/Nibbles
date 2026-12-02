using System.Text.Json;
using Avalonia;
using Avalonia.Styling;

namespace Nibbles.App;

/// <summary>The theme, font size and wrapping, kept in the user's application data.</summary>
internal sealed class Settings
{
    private static readonly string Location = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nibbles", "settings.json");

    /// <summary>"System", "Dark" or "Light".</summary>
    public string Theme { get; set; } = "System";

    public double FontSize { get; set; } = TextSizes.EditorFirst;

    /// <summary>Whether long lines wrap at the editor's edge instead of running off it.</summary>
    public bool WordWrap { get; set; }

    public static Settings Load()
    {
        try
        {
            Settings settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Location)) ?? new();
            settings.FontSize = Math.Clamp(settings.FontSize, TextSizes.EditorLeast, TextSizes.EditorMost);
            return settings;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
            File.WriteAllText(Location, JsonSerializer.Serialize(this));
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // The settings still hold for this run.
        }
    }

    public void ApplyTheme(Application app) => app.RequestedThemeVariant = Theme switch
    {
        "Dark" => ThemeVariant.Dark,
        "Light" => ThemeVariant.Light,
        _ => ThemeVariant.Default,
    };
}
