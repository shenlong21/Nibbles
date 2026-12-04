using System.Reflection;

namespace Nibbles.App;

/// <summary>What this build of Nibbles is.</summary>
internal static class Product
{
    /// <summary>The version in Directory.Build.props, without the commit a build adds after it.</summary>
    public static string Version { get; } = typeof(Product).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";
}
