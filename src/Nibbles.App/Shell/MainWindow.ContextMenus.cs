using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Nibbles.App.SourceControl;
using Nibbles.App.Terminals;
using Nibbles.Core.Files;
using Nibbles.Core.Scripts;
using Nibbles.Editor;
using Passenger.Editor;

namespace Nibbles.App.Shell;

/// <summary>The right-click menus of the editor and of a tab, made of the window's commands, and what those commands that act
/// on the file shown do.</summary>
internal sealed partial class MainWindow
{
    /// <summary>The file of the tab in front: an editor's, or a diff's.</summary>
    private string? ShownPath => tabBar.Selected is EditorTab { IsUntitled: false } or DiffTab ? tabBar.Selected.Path : null;

    private void StartContextMenus() => Tabs.AddHandler(ContextRequestedEvent, OnTabContext, RoutingStrategies.Bubble);

    /// <summary>Gives an editor its menu: at the pointer for a right-click, which the editor reports itself, and under the
    /// caret for the menu key and Shift+F10.</summary>
    private void OfferEditorMenu(CodeEditor editor)
    {
        editor.ContextMenuRequested += (_, at) => ShowEditorMenu(editor, atPointer: at is not null);
        editor.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Apps || KeyWords.Gesture(Shortcuts.ContextMenu).Matches(e))
            {
                e.Handled = true;
                editor.RequestContextMenu();
            }
        };
    }

    private void ShowEditorMenu(CodeEditor editor, bool atPointer)
    {
        Actions a = actions;
        ContextMenu menu = Made(
            a.Cut, a.Copy, a.Paste, a.SelectAll,
            null,
            a.GoToDefinition, a.FindUsages, a.GoToSymbol, a.RenameSymbol, a.FormatDocument,
            null,
            a.FoldAll, a.UnfoldAll,
            null,
            a.RunScript);
        if (!atPointer)
        {
            Point caret = editor.PointOf(editor.Selections.Primary.Caret);
            menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
            menu.PlacementRect = new Rect(caret, new Size(1, editor.LineHeight));
        }
        menu.Open(editor);
    }

    /// <summary>A tab's menu. The press that asks for it has put the tab in front, so its commands act on that one.</summary>
    private void OnTabContext(object? sender, ContextRequestedEventArgs e)
    {
        if (TabAt(e.Source) is not { } tab)
        {
            return;
        }
        e.Handled = true;
        tabBar.Selected = tab;
        Actions a = actions;
        ContextMenu menu = tab is TerminalTab terminalTab
            ? new ContextMenu
            {
                Items =
                {
                    ListMenus.Item("Move to Terminal Panel", () => MoveToPanel(terminalTab)),
                    ListMenus.Item("Close", () => tabBar.Close(terminalTab)),
                },
            }
            : Made(
                a.PinTab,
                null,
                a.CloseTab, a.CloseOthers, a.CloseToRight, a.CloseAll,
                null,
                a.CopyPath, a.ShowInFileManager, a.TerminalHere,
                null,
                a.ReopenClosed);
        menu.Open((Control)e.Source!);
    }

    /// <summary>A menu of commands, a separator where one is null.</summary>
    private static ContextMenu Made(params AppAction?[] entries)
    {
        ContextMenu menu = new();
        foreach (AppAction? action in entries)
        {
            menu.Items.Add(action is null ? new Separator() : Entry(action));
        }
        return menu;
    }

    private async void CopyText(string text)
    {
        if (Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    private void ShowInFileManager(string path)
    {
        try
        {
            if (FileManager.Showing(path) is { } start)
            {
                Process.Start(start)?.Dispose();
                return;
            }
            StatusBar.Said = "No file manager was found.";
        }
        catch (Exception failed) when (failed is Win32Exception or InvalidOperationException)
        {
            StatusBar.Said = $"Could not show the file: {failed.Message}";
        }
    }

    private void TerminalHere(string path)
    {
        if ((Directory.Exists(path) ? path : Path.GetDirectoryName(path)) is { } folder && Directory.Exists(folder))
        {
            terminal.New(ShellType.PowerShell, folder);
        }
        else
        {
            StatusBar.Said = "The file's folder is not there.";
        }
    }
}
