using Avalonia.Controls;

namespace Nibbles.App.Shell;

/// <summary>A button that runs one of the window's commands (<see cref="AppAction"/>), as Passenger's ActionButtons: a click
/// runs it as its keys do, and its tip names it and its keys, read from the command so the two never differ.</summary>
internal static class ActionButtons
{
    /// <summary>A bar's icon button for the command.</summary>
    public static Button Of(string icon, AppAction action) => Give(new Button(), icon, action);

    /// <summary>Makes a button a window's XAML declares the command's icon button. It is not there while the command's feature
    /// is off. With <paramref name="whileItCan"/> it is there only while the command can run (<see cref="AppAction.Can"/>):
    /// call <see cref="ShowWhileItCan"/> whenever that may have changed for another reason than the feature.</summary>
    public static T Give<T>(T button, string icon, AppAction action, bool whileItCan = false)
        where T : Button
    {
        ToolButtons.Give(button, icon, Tip(action), action.Keys);
        button.Click += (_, _) => action.Run();
        void Follow()
        {
            if (whileItCan)
            {
                ShowWhileItCan(button, action);
            }
            else
            {
                button.IsVisible = action.Offered;
            }
        }
        if (whileItCan || action.Feature is not null)
        {
            Follow();
        }
        if (action.Feature is { } feature)
        {
            button.AttachedToVisualTree += (_, _) =>
            {
                feature.Changed += Follow;
                Follow();
            };
            button.DetachedFromVisualTree += (_, _) => feature.Changed -= Follow;
        }
        return button;
    }

    /// <summary>Shows a button given with <c>whileItCan</c> only while its command can run.</summary>
    public static void ShowWhileItCan(Button button, AppAction action) => button.IsVisible = action.Can();

    /// <summary>Greys the button while its command cannot be run (<see cref="AppAction.Can"/>), keeping its tip, which a
    /// greyed button still shows and which says why (<see cref="AppAction.Why"/>). Called again whenever that may have changed.</summary>
    public static void Grey(Button button, AppAction action)
    {
        ToolTip.SetShowOnDisabled(button, true);
        bool can = action.Can();
        button.IsEnabled = can;
        if (action.Why is { } why && !can)
        {
            Tips.Greyed(button, Tip(action), action.Keys, why);
        }
        else
        {
            Tips.Set(button, Tip(action), action.Keys);
        }
    }

    /// <summary>The command's name as a tip says it: without the "…" a menu puts after one that asks more.</summary>
    private static string Tip(AppAction action) => action.Name.TrimEnd('…');
}
