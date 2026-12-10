using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Preferences;

namespace Nibbles.Ui;

/// <summary>The control that edits a declared setting, made from its kind: a tick box, a number box with its unit, a drop-down,
/// a line of text, a list of fonts. Each shows the setting's value in the object it is given and, when changed, sets the
/// value there and says so through <c>changed</c>.</summary>
public static class SettingEditors
{
    /// <summary>Said in the font list after a name that no installed family answers to.</summary>
    private const string NotInstalled = "(not installed)";

    private static Task<IReadOnlyList<string>>? families;

    /// <summary>The editor of <paramref name="setting"/> showing its value in <paramref name="settings"/>; for a font setting,
    /// <paramref name="carriedFont"/> is the family Nibbles carries, listed first after the choice that keeps no name.</summary>
    public static Control For<T>(Setting<T> setting, T settings, Action changed, string? carriedFont = null) where T : class, new() => setting switch
    {
        ToggleSetting<T> toggle => Toggle(toggle, settings, changed),
        NumberSetting<T> number => Number(number, settings, changed),
        ChoiceSetting<T> choice => Choice(choice, settings, changed),
        TextSetting<T> text => Text(text, settings, changed),
        FontSetting<T> font => Font(font, settings, changed, carriedFont),
        ActionSetting<T> action => Press(action),
        _ => throw new ArgumentException($"{setting.GetType().Name} has no editor", nameof(setting)),
    };

    private static Button Press<T>(ActionSetting<T> setting) where T : class, new()
    {
        Button button = Buttons.Of(setting.ButtonWords);
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.Click += async (_, _) => await setting.RunAsync(button);
        return button;
    }

    private static CheckBox Toggle<T>(ToggleSetting<T> setting, T settings, Action changed) where T : class, new()
    {
        CheckBox box = new() { IsChecked = setting.Value(settings), VerticalAlignment = VerticalAlignment.Center };
        box.IsCheckedChanged += (_, _) =>
        {
            setting.Set(settings, box.IsChecked == true);
            changed();
        };
        return box;
    }

    private static Control Number<T>(NumberSetting<T> setting, T settings, Action changed) where T : class, new()
    {
        NumericUpDown box = new()
        {
            Minimum = (decimal)setting.Least,
            Maximum = (decimal)setting.Most,
            Increment = (decimal)setting.Step,
            FormatString = setting.Decimals == 0 ? "0" : "0." + new string('0', setting.Decimals),
            Value = (decimal)setting.Value(settings),
            Width = Sizes.NumberField,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } next)
            {
                setting.Set(settings, (double)next);
                changed();
            }
        };
        if (setting.Unit is null && setting.Follows is null)
        {
            return box;
        }
        StackPanel line = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Normal, Children = { box } };
        if (setting.Unit is { } unit)
        {
            line.Children.Add(new TextBlock { Text = unit, VerticalAlignment = VerticalAlignment.Center });
        }
        if (setting.Follows is { } follows)
        {
            CheckBox same = new() { Content = follows.Words, IsChecked = !follows.Given(settings), VerticalAlignment = VerticalAlignment.Center };
            box.IsEnabled = same.IsChecked != true;
            same.IsCheckedChanged += (_, _) =>
            {
                bool following = same.IsChecked == true;
                box.IsEnabled = !following;
                if (following)
                {
                    follows.Unset(settings);
                }
                else
                {
                    setting.Set(settings, setting.Value(settings));
                }
                changed();
            };
            line.Children.Add(same);
        }
        return line;
    }

    private static ComboBox Choice<T>(ChoiceSetting<T> setting, T settings, Action changed) where T : class, new()
    {
        IReadOnlyList<SettingChoice> choices = setting.Choices();
        ComboBox box = new()
        {
            ItemsSource = choices.Select(c => c.Words).ToList(),
            SelectedIndex = IndexOf(choices, setting.Value(settings)),
            MaxWidth = Sizes.OptionEditor,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex >= 0)
            {
                setting.Set(settings, choices[box.SelectedIndex].Value);
                changed();
            }
        };
        return box;
    }

    private static int IndexOf(IReadOnlyList<SettingChoice> choices, string? value)
    {
        for (int i = 0; i < choices.Count; i++)
        {
            if (string.Equals(choices[i].Value, value, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static TextBox Text<T>(TextSetting<T> setting, T settings, Action changed) where T : class, new()
    {
        TextBox box = new() { Text = setting.Value(settings), MaxWidth = Sizes.OptionEditor, HorizontalAlignment = HorizontalAlignment.Stretch };
        box.TextChanged += (_, _) =>
        {
            setting.Set(settings, TextSetting<T>.Trimmed(box.Text));
            changed();
        };
        return box;
    }

    /// <summary>One line of the font list: the family it sets (null for the first, which keeps none) and the words shown.</summary>
    private sealed record FontChoice(string? Name, string Shown);

    private static ComboBox Font<T>(FontSetting<T> setting, T settings, Action changed, string? carried) where T : class, new()
    {
        string? chosen = setting.Value(settings);
        ComboBox box = new() { MaxWidth = Sizes.OptionEditor, HorizontalAlignment = HorizontalAlignment.Stretch };
        box.ItemTemplate = new FuncDataTemplate<FontChoice>((choice, _) => new TextBlock
        {
            Text = choice?.Shown,
            FontFamily = choice?.Name is { } name && !choice.Shown.EndsWith(NotInstalled, StringComparison.Ordinal) ? new FontFamily(name) : FontFamily.Default,
            VerticalAlignment = VerticalAlignment.Center,
        });
        bool filling = false;
        Fill(null);
        box.SelectionChanged += (_, _) =>
        {
            if (!filling && box.SelectedItem is FontChoice choice)
            {
                chosen = choice.Name;
                setting.Set(settings, choice.Name);
                changed();
            }
        };
        // The installed families are found off the UI thread: the list shows its first lines meanwhile.
        Installed().ContinueWith(found =>
        {
            if (found.IsCompletedSuccessfully)
            {
                Fill(found.Result);
            }
            else
            {
                // A list that cannot be read leaves the first lines; the fault is marked seen.
                GC.KeepAlive(found.Exception);
            }
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.FromCurrentSynchronizationContext());
        return box;

        void Fill(IReadOnlyList<string>? installed)
        {
            List<FontChoice> choices = [new(null, setting.NoneWords)];
            if (carried is not null)
            {
                choices.Add(new(carried, carried));
            }
            choices.AddRange((installed ?? []).Where(name => !string.Equals(name, carried, StringComparison.OrdinalIgnoreCase)).Select(name => new FontChoice(name, name)));
            int at = chosen is null ? 0 : choices.FindIndex(c => string.Equals(c.Name, chosen, StringComparison.OrdinalIgnoreCase));
            if (at < 0)
            {
                // A name kept but not listed (yet) stays, and says so once the installed ones are known.
                choices.Insert(1, new(chosen, installed is null ? chosen! : $"{chosen} {NotInstalled}"));
                at = 1;
            }
            filling = true;
            box.ItemsSource = choices;
            box.SelectedIndex = at;
            filling = false;
        }
    }

    /// <summary>The installed families' names in order, found once, off the UI thread.</summary>
    private static Task<IReadOnlyList<string>> Installed() => families ??= Task.Run<IReadOnlyList<string>>(() =>
        [.. FontManager.Current.SystemFonts.Select(f => f.Name).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)]);
}
