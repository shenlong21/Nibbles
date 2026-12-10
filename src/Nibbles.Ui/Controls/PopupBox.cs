using System.Runtime.CompilerServices;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Nibbles.Ui;

/// <summary>Every popup over the window is one (the palette and what it lists, Find in Files, Usages): the frame
/// (the <c>popup</c> style), a <see cref="PopupTitle"/> over its <see cref="Body"/>, at a width from
/// <see cref="PopupFrame"/>, and the keys held in it as Passenger's <c>PopupFrame.HoldKeys</c> holds them:
/// <list type="bullet">
/// <item>Tab and Shift+Tab go round its tab stops (its field, options, link and list) and never leave it; a field they bring
/// the keys back to keeps its caret and selection.</item>
/// <item>Escape gives up from anywhere in it, raising <see cref="GaveUp"/>.</item>
/// <item>Enter chooses from anywhere (<see cref="Choose"/>) where nothing took it: on an option it chooses and the option
/// stays as it was; a button with words keeps Enter as its own click.</item>
/// <item>Ctrl+Tab is left alone, so the tab switcher keeps working.</item>
/// </list>
/// A rule test fails a popup that is not one (<c>DesignRulesTests.PopupsTakeTheSharedFrame</c>).</summary>
public class PopupBox : Border
{
    /// <summary>Where each field stood as Tab took the keys from it: its caret and selection.</summary>
    private static readonly ConditionalWeakTable<TextBox, StrongBox<(int Caret, int Start, int End)>> Left = [];

    private readonly StackPanel stack;
    private Control? body;

    /// <param name="title">The popup's name, which also names it for a screen reader.</param>
    /// <param name="width">A width from <see cref="PopupFrame"/>.</param>
    public PopupBox(string title, double width)
    {
        Title = new PopupTitle(title);
        Width = width;
        Classes.Add(StyleClasses.Popup);
        AutomationProperties.SetName(this, title);
        Title.Renamed += named => AutomationProperties.SetName(this, named);
        stack = new StackPanel { Children = { Title } };
        Child = stack;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        AddHandler(KeyDownEvent, OnKeyTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyDownEvent, OnKeyBubble, RoutingStrategies.Bubble);
        AddHandler(GotFocusEvent, PutBack, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>The title row: its name, what it found, its link.</summary>
    public PopupTitle Title { get; }

    /// <summary>What the popup holds under its title.</summary>
    public Control? Body
    {
        get => body;
        set
        {
            if (body is not null)
            {
                stack.Children.Remove(body);
            }
            body = value;
            if (value is not null)
            {
                stack.Children.Add(value);
            }
        }
    }

    /// <summary>Raised when Escape is pressed anywhere in the popup: the layer it shows on closes it.</summary>
    public event Action? GaveUp;

    /// <summary>What Enter does where nothing in the popup took it: chooses what is chosen.</summary>
    protected virtual void Choose()
    {
    }

    private void OnKeyTunnel(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab when e.Source is TextBox field:
                Left.AddOrUpdate(field, new StrongBox<(int, int, int)>((field.CaretIndex, field.SelectionStart, field.SelectionEnd)));
                break;
            case Key.Escape when !e.Handled:
                e.Handled = true;
                GaveUp?.Invoke();
                break;
            case Key.Enter when !e.Handled && e.KeyModifiers == KeyModifiers.None && e.Source is ToggleButton:
                // Caught on its way down, or the option would turn: Enter chooses.
                e.Handled = true;
                Choose();
                break;
        }
    }

    private void OnKeyBubble(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = true;
            Choose();
        }
    }

    /// <summary>A field Tab brings the keys back to, which would select all of itself, stands as Tab took them from it.</summary>
    private static void PutBack(object? sender, FocusChangedEventArgs e)
    {
        if (e.NavigationMethod != NavigationMethod.Tab || e.Source is not TextBox field
            || !Left.TryGetValue(field, out StrongBox<(int Caret, int Start, int End)>? stood))
        {
            return;
        }
        int length = field.Text?.Length ?? 0;
        field.CaretIndex = Math.Min(stood.Value.Caret, length);
        field.SelectionStart = Math.Min(stood.Value.Start, length);
        field.SelectionEnd = Math.Min(stood.Value.End, length);
    }
}
