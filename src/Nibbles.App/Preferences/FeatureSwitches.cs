using Nibbles.Core.Features;
using Nibbles.Core.Preferences;

namespace Nibbles.App.Preferences;

/// <summary>What ties each feature (<see cref="AppFeatures"/>) to its setting, which has the feature's name. The one place
/// that turns features on and off (docs/feature-switches.md).</summary>
internal static class FeatureSwitches
{
    /// <summary>A feature's setting.</summary>
    public static ToggleSetting<Settings> Of(Feature feature) => Declared.All.Of(feature.Name) as ToggleSetting<Settings>
        ?? throw new InvalidOperationException($"{feature.Name} has no switch: declare a ToggleSetting of that name in Declared.cs (docs/feature-switches.md).");

    public static bool IsSwitch(Setting<Settings> setting) => AppFeatures.All.Any(feature => feature.Name == setting.Member);

    /// <summary>Turns every feature as the settings say: as a window is made, and at each change of a switch.</summary>
    public static void PutInForce(Settings settings)
    {
        foreach (Feature feature in AppFeatures.All)
        {
            feature.Turn(Of(feature).Value(settings));
        }
    }

    /// <summary>What a feature's row is greyed by: the features it is a part of, as these settings have them.</summary>
    public static SettingWhen<Settings> PartOf(Feature parent, string why) => new(settings => IsOnIn(settings, parent), why);

    private static bool IsOnIn(Settings settings, Feature feature) =>
        Of(feature).Value(settings) && (feature.Parent is null || IsOnIn(settings, feature.Parent));
}
