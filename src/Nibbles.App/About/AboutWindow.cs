using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input.Platform;

namespace Nibbles.App.About;

/// <summary>Which Nibbles this is: its version, the commit it was built from and what it runs on, with the same words put on
/// the clipboard for a report of a fault, and the licences of what it is made with.</summary>
internal sealed class AboutWindow : DialogWindow
{
    public AboutWindow(Action licences) : base("About Nibbles", PopupFrame.Narrow)
    {
        Button copy = Buttons.Of("Copy for a bug report", async () =>
        {
            if (Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(Report);
            }
        });
        Content = Dialogs.WithFooter(
            new StackPanel
            {
                Spacing = Gaps.Normal,
                Children =
                {
                    new TextBlock { Text = "A lightweight IDE for scripts and text files." },
                    new SelectableTextBlock { Text = Report },
                    new TextBlock { Text = "MIT licence.", Classes = { StyleClasses.Muted } },
                },
            },
            copy,
            Buttons.Of("Licences", () =>
            {
                Close();
                licences();
            }),
            Buttons.Default("Close", Close));
    }

    /// <summary>What a report of a fault should say of this copy.</summary>
    public static string Report => string.Join(Environment.NewLine,
        $"Nibbles {Product.Version}" + (Product.Commit is { } commit ? $" ({commit})" : string.Empty),
        $"{RuntimeInformation.OSDescription} ({RuntimeInformation.ProcessArchitecture})",
        RuntimeInformation.FrameworkDescription);
}
