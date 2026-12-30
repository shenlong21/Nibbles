using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Nibbles.App.ServerFiles;
using Nibbles.App.SourceControl;
using Nibbles.App.Terminals;
using Nibbles.Core.Files;
using Nibbles.Core.Programs;
using Nibbles.Editor;
using Passenger.Editor;

namespace Nibbles.App.Shell;

/// <summary>The right-click menus of the editor and of a tab, made of the window's commands, and what those commands that act
/// on the file shown do.</summary>
internal sealed partial class MainWindow
{
    /// <summary>The file of the tab in front: an editor's, or a diff's.</summary>
    private string? ShownPath => tabBar.Selected is EditorTab { IsUntitled: false, IsRemote: false } or DiffTab ? tabBar.Selected.Path : null;

    /// <summary>The path Copy Path copies: the file's, or a file on a server's path there, or a server page's folder.</summary>
    private string? CopiablePath => tabBar.Selected is ServerPage page ? page.Folder : server.RemotePathOf(tabBar.Selected) ?? ShownPath;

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

    /// <summary>The editor's right-click menu, made but not shown.</summary>
    internal ContextMenu EditorMenu()
    {
        Actions a = actions;
        return Made(
            a.Cut, a.Copy, a.Paste, a.PasteAsPlainText, a.SelectAll,
            null,
            a.GoToDefinition, a.FindUsages, a.GoToSymbol, a.RenameSymbol, a.FormatDocument,
            null,
            FoldingMenu(),
            null,
            a.RunScript);
    }

    private void ShowEditorMenu(CodeEditor editor, bool atPointer)
    {
        ContextMenu menu = EditorMenu();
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
        TabMenu(tab).Open((Control)e.Source!);
    }

    /// <summary>A tab's right-click menu, made but not shown.</summary>
    internal ContextMenu TabMenu(ITab tab)
    {
        Actions a = actions;
        return tab is TerminalTab terminalTab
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
                a.CloseTab, a.CloseOthers, a.CloseToLeft, a.CloseToRight, a.CloseAll,
                null,
                a.CopyPath, a.ShowInFileManager, a.TerminalHere,
                null,
                a.ReopenClosed);
    }

    /// <summary>A menu of commands, a separator where one is null; a submenu already made stands as it is.</summary>
    private static ContextMenu Made(params object?[] entries)
    {
        ContextMenu menu = new();
        foreach (object? entry in entries)
        {
            menu.Items.Add(entry switch
            {
                AppAction action => Entry(action),
                Control made => made,
                _ => new Separator(),
            });
        }
        return menu;
    }

    /// <summary>The one way the window puts text on the clipboard: what it puts there it remembers, for Paste from History.
    /// A password goes by <see cref="Nibbles.Core.Remote.PrivateClipboard"/> instead, and is never remembered.</summary>
    private async void CopyText(string text)
    {
        pasteHistory.Remember(text, wholeLines: false);
        if (Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    private void ShowInFileManager(string path)
    {
        try
        {
            if (FileManager.Showing(path, Folder) is { } start)
            {
                ChildProcesses.StartApart(start, Folder);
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
            terminal.New(((ITerminalsHost)this).Shell, folder);
        }
        else
        {
            StatusBar.Said = "The file's folder is not there.";
        }
    }
}
