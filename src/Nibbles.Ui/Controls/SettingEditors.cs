using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.Core.Preferences;

namespace Nibbles.Ui;

/// <summary>An editor of several lines, set at the top of its row (<see cref="VerticalAlignment.Top"/>): its row's label stands
/// level with the first of its lines, not with its middle.</summary>
internal interface IFirstLine
{
    /// <summary>Where the middle of the first line stands below the editor's top, once it is measured.</summary>
    double FirstLineCentre { get; }
}

/// <summary>The control that edits a declared setting, made from its kind: a tick box, a number box with its unit, a drop-down,
/// a line of text, a list of fonts, a button, a list of things kept elsewhere. One that keeps a value shows it from the object it is given and, when changed, sets the
/// value there and says so through <c>changed</c>.</summary>
public static class SettingEditors
{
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
        ListSetting<T> list => new Listed<T>(list),
        _ => throw new ArgumentException($"{setting.GetType().Name} has no editor", nameof(setting)),
    };

    private static Button Press<T>(ActionSetting<T> setting) where T : class, new()
    {
        Button button = Buttons.Of(setting.ButtonWords);
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.Click += async (_, _) => await setting.RunAsync(button);
        return button;
    }

    /// <summary>A <see cref="ListSetting{T}"/>'s entries, one under another: the name, wrapped so that a long path is read
    /// whole, the entry's button at its right and the detail under it; its words for none in their place. It grows with the
    /// page. It listens for changes only while it is in a window, and keys that were on a button stay in it when the entries
    /// change.</summary>
    private sealed class Listed<T> : StackPanel, IFirstLine where T : class, new()
    {
        private readonly ListSetting<T> setting;
        private readonly List<(string Name, TextBlock Words, Button Button)> entries = [];
        private EmptyState? none;
        private IDisposable? listening;

        /// <summary>Whether the button that last had the keys was reached with them, and so is shown to have them.</summary>
        private bool ringed;

        public Listed(ListSetting<T> setting)
        {
            this.setting = setting;
            // Wider than a name and its detail stand apart, so that each entry reads as one.
            Spacing = Gaps.Wide;
            MaxWidth = Sizes.OptionEditor;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Top;
            // The row's note is said of the whole list: it stands further from the last entry than that one's detail does.
            if (setting.Row?.NoteShown is not null)
            {
                Margin = new Thickness(0, 0, 0, Gaps.Wide);
            }
            // Holds the keys once the last entry has gone; Tab does not stop here.
            Focusable = true;
            KeyboardNavigation.SetIsTabStop(this, false);
            Fill();
        }

        public double FirstLineCentre
        {
            get
            {
                if (entries is [(_, { } name, { } button), ..])
                {
                    // The name stands in the middle of a line as tall as the button, or fills it where it wraps past that.
                    return (Math.Max(0, button.DesiredSize.Height - name.DesiredSize.Height) + LineOf(name)) / 2;
                }
                return none?.Children.OfType<TextBlock>().FirstOrDefault() is { } words ? LineOf(words) / 2 : 0;
            }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            listening = setting.Listen(Changed);
            // It may have changed while nobody listened.
            Fill();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            listening?.Dispose();
            listening = null;
            base.OnDetachedFromVisualTree(e);
        }

        private static double LineOf(TextBlock words) => words.TextLayout.TextLines is [{ } line, ..] ? line.Height : 0;

        private void Changed()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Post(Changed);
            }
            else if (listening is not null)
            {
                Fill();
            }
        }

        private void Fill()
        {
            Control? focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
            bool keys = focused is not null && (focused == this || this.IsVisualAncestorOf(focused));
            int at = entries.FindIndex(e => e.Button == focused);
            string? name = at < 0 ? null : entries[at].Name;

            Children.Clear();
            entries.Clear();
            none = null;
            foreach (ListedEntry entry in setting.Entries())
            {
                Children.Add(Row(entry));
            }
            if (entries.Count == 0)
            {
                none = new EmptyState { Margin = default, HorizontalAlignment = HorizontalAlignment.Left };
                none.Say(setting.NoneWords);
                Children.Add(none);
            }
            if (keys)
            {
                TakeKeys(name, at);
            }
        }

        /// <summary>Puts the keys on the button of the entry of that name, else of the one that now stands at its place, else
        /// on the list itself.</summary>
        private void TakeKeys(string? name, int at)
        {
            int same = entries.FindIndex(e => e.Name == name);
            int next = same >= 0 ? same : Math.Min(Math.Max(at, 0), entries.Count - 1);
            Control takes = next < 0 ? this : entries[next].Button;
            takes.Focus(ringed ? NavigationMethod.Tab : NavigationMethod.Unspecified);
        }

        private Grid Row(ListedEntry entry)
        {
            TextBlock name = new() { Text = entry.Name, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Button button = Buttons.Of(entry.ButtonWords);
            button.Margin = new Thickness(Gaps.Wide, 0, 0, 0);
            button.VerticalAlignment = VerticalAlignment.Center;
            // A reader is told which entry's button it is.
            AutomationProperties.SetName(button, $"{entry.ButtonWords} {entry.Name}");
            Grid.SetColumn(button, 1);
            int at = entries.Count;
            entries.Add((entry.Name, name, button));
            button.GotFocus += (_, e) => ringed = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
            button.Click += async (_, _) =>
            {
                await entry.RunAsync(button);
                // A dialog the button opened may have had the keys while the entry went.
                if (listening is not null && !this.IsVisualAncestorOf(button)
                    && TopLevel.GetTopLevel(this) is { } top && top.FocusManager?.GetFocusedElement() is null)
                {
                    TakeKeys(entry.Name, at);
                }
            };
            Grid row = new()
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
                Children = { name, button },
            };
            if (entry.Detail is not null)
            {
                TextBlock detail = FormRows.Note(entry.Detail);
                Grid.SetRow(detail, 1);
                row.Children.Add(detail);
            }
            return row;
        }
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
        IReadOnlyList<SettingChoice> choices = setting.Choices(settings);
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
            FontFamily = choice?.Name is { } name && !choice.Shown.EndsWith(OptionWords.NotInstalled, StringComparison.Ordinal) ? new FontFamily(name) : FontFamily.Default,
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
                choices.Insert(1, new(chosen, installed is null ? chosen! : $"{chosen} {OptionWords.NotInstalled}"));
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
