namespace Nibbles.Core.Preferences;

/// <summary>A setting of the kept object <typeparamref name="T"/>, declared once: its member's name in the file it is kept
/// in, what it allows, and its own row in Settings where it has one. The window, the search and the loading's clamp all
/// come from the declaration. Its default is what a new <typeparamref name="T"/> holds.</summary>
public abstract class Setting<T> where T : class, new()
{
    protected Setting(string member, SettingRow? row)
    {
        Member = member;
        Row = row;
    }

    /// <summary>Its name in the file it is kept in, written <c>nameof(Settings.X)</c>.</summary>
    public string Member { get; }

    /// <summary>Where it stands in Settings; null for a setting that is kept but has no row.</summary>
    public SettingRow? Row { get; }

    /// <summary>What turns its row off, and why; null while nothing does.</summary>
    public SettingWhen<T>? When { get; init; }

    /// <summary>Whether it holds its default in <paramref name="settings"/>.</summary>
    public abstract bool IsDefault(T settings);

    /// <summary>Puts its default back in <paramref name="settings"/>.</summary>
    public abstract void Reset(T settings);

    /// <summary>Brings its value in <paramref name="settings"/> into what it allows.</summary>
    public abstract void Clamp(T settings);
}

/// <summary>A setting of one value of type <typeparamref name="TValue"/>.</summary>
public abstract class Setting<T, TValue> : Setting<T> where T : class, new()
{
    private readonly Func<T, TValue> get;
    private readonly Action<T, TValue> set;
    private readonly Func<T, bool>? isDefault;
    private readonly Action<T>? reset;

    /// <summary>A setting read by <c>get</c> and written by <c>set</c>. <c>isDefault</c> and <c>reset</c> are given where
    /// "default" is not the new object's value (a size chosen or not).</summary>
    protected Setting(string member, Func<T, TValue> get, Action<T, TValue> set, SettingRow? row, Func<T, bool>? isDefault, Action<T>? reset)
        : base(member, row)
    {
        this.get = get;
        this.set = set;
        this.isDefault = isDefault;
        this.reset = reset;
    }

    public TValue Value(T settings) => get(settings);

    public void Set(T settings, TValue value) => set(settings, value);

    /// <summary>The value a new object holds.</summary>
    public TValue Default => get(new T());

    public override bool IsDefault(T settings) => isDefault?.Invoke(settings) ?? EqualityComparer<TValue>.Default.Equals(get(settings), Default);

    public override void Reset(T settings)
    {
        if (reset is not null)
        {
            reset(settings);
        }
        else
        {
            set(settings, Default);
        }
    }
}

/// <summary>A setting on or off.</summary>
public sealed class ToggleSetting<T>(string member, Func<T, bool> get, Action<T, bool> set, SettingRow? row = null)
    : Setting<T, bool>(member, get, set, row, null, null) where T : class, new()
{
    public override void Clamp(T settings)
    {
    }
}

/// <summary>A number a nullable setting follows another value by: while <see cref="Given"/> says it was not chosen, it
/// shows the value it follows and stays unchosen until changed.</summary>
public sealed record NumberFollows<T>(string Words, Func<T, bool> Given, Action<T> Unset);

/// <summary>A number held between <see cref="Least"/> and <see cref="Most"/>, changed in steps of <see cref="Step"/>.</summary>
public sealed class NumberSetting<T> : Setting<T, double> where T : class, new()
{
    public NumberSetting(string member, Func<T, double> get, Action<T, double> set, double least, double most, double step,
        SettingRow? row = null, int decimals = 0, string? unit = null, NumberFollows<T>? follows = null,
        Func<T, bool>? isDefault = null, Action<T>? reset = null)
        : base(member, get, set, row, isDefault ?? (follows is null ? null : s => !follows.Given(s)), reset ?? (follows is null ? null : follows.Unset))
    {
        Least = least;
        Most = most;
        Step = step;
        Decimals = decimals;
        Unit = unit;
        Follows = follows;
    }

    public double Least { get; }

    public double Most { get; }

    public double Step { get; }

    /// <summary>The places after the point the box shows.</summary>
    public int Decimals { get; }

    /// <summary>What stands after the box ("px"), if anything.</summary>
    public string? Unit { get; }

    /// <summary>Set where the number may be left to follow another value.</summary>
    public NumberFollows<T>? Follows { get; }

    public override void Clamp(T settings)
    {
        if (Follows is not null && !Follows.Given(settings))
        {
            return;
        }
        double value = Value(settings);
        Set(settings, double.IsNaN(value) ? Default : Math.Clamp(value, Least, Most));
    }
}

/// <summary>One of a list of values, each shown by its own words.</summary>
public sealed record SettingChoice(string Value, string Words);

/// <summary>One of a list of values (the list is asked for each time, so Theme can list the palettes found); a value that
/// is not in it goes back to the default, unless <paramref name="keepsUnknown"/> (a name that may belong to a list not
/// found yet, such as a user theme that failed to load this start, is kept: whoever uses it falls back then).</summary>
public sealed class ChoiceSetting<T>(string member, Func<T, string> get, Action<T, string> set, Func<IReadOnlyList<SettingChoice>> choices, SettingRow? row = null, bool keepsUnknown = false)
    : Setting<T, string>(member, get, set, row, null, null) where T : class, new()
{
    public IReadOnlyList<SettingChoice> Choices() => choices();

    /// <summary>The words for a kept value that is not in the list ("Zsh (not installed)"), so that it can be shown as the
    /// chosen one; null, or giving null, where such a value is not shown.</summary>
    public Func<string, string?>? Missing { get; init; }

    /// <summary>The choices to show for <paramref name="settings"/>: the list, and after it the kept value where the list
    /// lacks it and <see cref="Missing"/> has words for it.</summary>
    public IReadOnlyList<SettingChoice> Choices(T settings)
    {
        IReadOnlyList<SettingChoice> listed = Choices();
        string value = Value(settings);
        return Listed(listed, value) || Missing?.Invoke(value) is not { } words ? listed : [.. listed, new(value, words)];
    }

    public override void Clamp(T settings)
    {
        string? value = Value(settings);
        if (value is null)
        {
            Set(settings, Default);
        }
        else if (!keepsUnknown && !Listed(Choices(), value))
        {
            Set(settings, Default);
        }
    }

    private static bool Listed(IReadOnlyList<SettingChoice> list, string value) =>
        list.Any(choice => string.Equals(choice.Value, value, StringComparison.Ordinal));
}

/// <summary>A line of text, a blank one kept as null.</summary>
public sealed class TextSetting<T>(string member, Func<T, string?> get, Action<T, string?> set, SettingRow? row = null)
    : Setting<T, string?>(member, get, set, row, null, null) where T : class, new()
{
    public override void Clamp(T settings) => Set(settings, Trimmed(Value(settings)));

    /// <summary>A text as it is kept: trimmed, null where blank.</summary>
    public static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>A font family by name, or null for the choice <see cref="NoneWords"/> says ("As the theme"). Core says only
/// that; the list of families is the design system's.</summary>
public sealed class FontSetting<T>(string member, Func<T, string?> get, Action<T, string?> set, string noneWords, SettingRow? row = null)
    : Setting<T, string?>(member, get, set, row, null, null) where T : class, new()
{
    /// <summary>The words of the first choice, which keeps no name.</summary>
    public string NoneWords => noneWords;

    public override void Clamp(T settings) => Set(settings, TextSetting<T>.Trimmed(Value(settings)));
}

/// <summary>A row that keeps nothing: a button that does something (opens a folder). Its member is the row's own name, not
/// one of the kept object's.</summary>
public sealed class ActionSetting<T>(string member, string buttonWords, Func<object, Task> run, SettingRow row)
    : Setting<T>(member, row) where T : class, new()
{
    /// <summary>The words on the button.</summary>
    public string ButtonWords => buttonWords;

    /// <summary>Does what the button is for; given the button, so it may find its window.</summary>
    public Task RunAsync(object button) => run(button);

    public override bool IsDefault(T settings) => true;

    public override void Reset(T settings)
    {
    }

    public override void Clamp(T settings)
    {
    }
}

/// <summary>One entry of a <see cref="ListSetting{T}"/>: what it is, what is said of it, and the words on its button with what
/// the button does (given the button, so it may find its window).</summary>
public sealed record ListedEntry(string Name, string? Detail, string ButtonWords, Func<object, Task> RunAsync);

/// <summary>A row that lists things kept elsewhere, each with one button. It keeps nothing, as <see cref="ActionSetting{T}"/>:
/// its member is the row's own name. The entries are read each time they are shown; <c>listen</c> takes what to call when
/// they have changed (from any thread) and gives back what stops the calls.</summary>
public sealed class ListSetting<T>(string member, Func<IReadOnlyList<ListedEntry>> entries, string noneWords, Func<Action, IDisposable> listen, SettingRow row)
    : Setting<T>(member, row) where T : class, new()
{
    /// <summary>What the row says while there is no entry.</summary>
    public string NoneWords => noneWords;

    /// <summary>The entries as they are now.</summary>
    public IReadOnlyList<ListedEntry> Entries() => entries();

    /// <summary>Calls <paramref name="changed"/> after each change of the entries, until the result is disposed.</summary>
    public IDisposable Listen(Action changed) => listen(changed);

    public override bool IsDefault(T settings) => true;

    public override void Reset(T settings)
    {
    }

    public override void Clamp(T settings)
    {
    }
}
