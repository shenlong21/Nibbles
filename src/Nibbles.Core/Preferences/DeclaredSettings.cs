namespace Nibbles.Core.Preferences;

/// <summary>Every setting of the kept object, in the order Settings shows them: the one list the window, the search and the
/// load's clamp all read.</summary>
public sealed class DeclaredSettings<T> where T : class, new()
{
    private readonly Dictionary<string, Setting<T>> byMember;

    public DeclaredSettings(IReadOnlyList<Setting<T>> all)
    {
        All = all;
        byMember = [];
        foreach (Setting<T> setting in all)
        {
            if (!byMember.TryAdd(setting.Member, setting))
            {
                throw new ArgumentException($"{setting.Member} is declared twice", nameof(all));
            }
        }
    }

    public IReadOnlyList<Setting<T>> All { get; }

    /// <summary>The settings that have a row.</summary>
    public IEnumerable<Setting<T>> WithRows => All.Where(s => s.Row is not null);

    /// <summary>The setting kept under a member's name, or null.</summary>
    public Setting<T>? Of(string member) => byMember.GetValueOrDefault(member);

    /// <summary>Brings every setting into what it allows: the one clamp of a load.</summary>
    public void Clamp(T settings)
    {
        foreach (Setting<T> setting in All)
        {
            setting.Clamp(settings);
        }
    }
}
