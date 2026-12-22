namespace Nibbles.Core.Features;

/// <summary>A part of Nibbles that one switch turns off: a whole tool window, or no more than an animation. Whoever does the
/// feature's work asks <see cref="IsOn"/> as it does it, so a change holds at once. Each is declared in
/// <see cref="AppFeatures"/> and has a setting of its name (docs/feature-switches.md).</summary>
public sealed class Feature
{
    private bool on = true;

    /// <param name="name">Its name, which is also its setting's.</param>
    /// <param name="parent">The feature it is a part of, and goes off with.</param>
    public Feature(string name, Feature? parent = null)
    {
        Name = name;
        Parent = parent;
        parent?.Changed += FollowParent;
    }

    /// <summary>It went on or off, by its own switch or with what it is a part of: for what is on screen or running already.
    /// A feature lives as long as the app, so whatever listens lets go as it leaves.</summary>
    public event Action? Changed;

    public string Name { get; }

    public Feature? Parent { get; }

    /// <summary>Whether it is in use: its own switch is on, and so is every feature it is a part of.</summary>
    public bool IsOn => on && Parent is not { IsOn: false };

    /// <summary>Sets its own switch. In the app only the settings do this, so that what Settings shows is what holds.</summary>
    public void Turn(bool to)
    {
        bool was = IsOn;
        on = to;
        if (IsOn != was)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>With its own switch off it was off already, whatever its whole does.</summary>
    private void FollowParent()
    {
        if (on)
        {
            Changed?.Invoke();
        }
    }
}
